using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Application.Services;

/// <summary>Checks/updates sitter availability and detects date-range conflicts with existing bookings.</summary>
public class AvailabilityService
{
    private readonly AleefiDbContext _db;

    private static readonly BookingStatus[] BlockingStatuses =
    {
        BookingStatus.Accepted, BookingStatus.Confirmed, BookingStatus.InProgress
    };

    public AvailabilityService(AleefiDbContext db)
    {
        _db = db;
    }

    /// <summary>True if the provider has no explicit "unavailable" day and no overlapping active booking in the range.</summary>
    public async Task<bool> IsAvailableAsync(int providerId, DateOnly start, DateOnly end, int? excludeBookingId = null, CancellationToken ct = default)
    {
        var blockedDay = await _db.AvailabilitySlots
            .AnyAsync(s => s.ProviderId == providerId && !s.IsAvailable && s.Date >= start && s.Date <= end, ct);
        if (blockedDay) return false;

        var overlapping = await _db.Bookings.AnyAsync(b =>
            b.ProviderId == providerId &&
            b.Id != (excludeBookingId ?? -1) &&
            BlockingStatuses.Contains(b.Status) &&
            b.StartDate <= end && b.EndDate >= start, ct);

        return !overlapping;
    }

    public async Task SetAvailabilityAsync(int providerId, DateOnly date, bool isAvailable, string? note, CancellationToken ct = default)
    {
        var slot = await _db.AvailabilitySlots.FirstOrDefaultAsync(s => s.ProviderId == providerId && s.Date == date, ct);
        if (slot is null)
        {
            _db.AvailabilitySlots.Add(new AvailabilitySlot { ProviderId = providerId, Date = date, IsAvailable = isAvailable, Note = note });
        }
        else
        {
            slot.IsAvailable = isAvailable;
            slot.Note = note;
        }
        await _db.SaveChangesAsync(ct);
    }
}
