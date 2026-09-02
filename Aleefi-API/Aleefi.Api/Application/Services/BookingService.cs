using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Application.Interfaces;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Application.Services;

public record ServiceResult<T>(bool Success, T? Value, string? Error)
{
    public static ServiceResult<T> Ok(T value) => new(true, value, null);
    public static ServiceResult<T> Fail(string error) => new(false, default, error);
}

/// <summary>
/// Orchestrates the booking lifecycle: request -> accept/decline (with pricing snapshot) ->
/// confirm (payment captured) -> in progress (report cards / check-ins) -> complete -> cancel.
/// </summary>
public class BookingService
{
    private readonly AleefiDbContext _db;
    private readonly PricingService _pricing;
    private readonly AvailabilityService _availability;
    private readonly IPushNotificationSender _push;

    public BookingService(AleefiDbContext db, PricingService pricing, AvailabilityService availability, IPushNotificationSender push)
    {
        _db = db;
        _pricing = pricing;
        _availability = availability;
        _push = push;
    }

    public async Task<ServiceResult<BookingDto>> CreateAsync(int customerId, CreateBookingRequest request, CancellationToken ct = default)
    {
        if (request.EndDate < request.StartDate)
            return ServiceResult<BookingDto>.Fail("End date cannot be before start date.");

        if (request.PetIds.Count == 0)
            return ServiceResult<BookingDto>.Fail("Select at least one pet.");

        var pets = await _db.Pets.Where(p => p.CustomerId == customerId && request.PetIds.Contains(p.Id)).ToListAsync(ct);
        if (pets.Count != request.PetIds.Count)
            return ServiceResult<BookingDto>.Fail("One or more pets are invalid for this account.");

        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.Id == request.ProviderId, ct);
        if (provider is null || !provider.IsApproved)
            return ServiceResult<BookingDto>.Fail("Provider not found or not approved.");

        var sitterService = await _db.SitterServices
            .FirstOrDefaultAsync(s => s.ProviderId == request.ProviderId && s.ServiceCategoryId == request.ServiceCategoryId && s.IsActive, ct);
        if (sitterService is null)
            return ServiceResult<BookingDto>.Fail("This sitter does not offer the selected service.");

        var category = await _db.ServiceCategories.FirstAsync(c => c.Id == request.ServiceCategoryId, ct);

        var available = await _availability.IsAvailableAsync(request.ProviderId, request.StartDate, request.EndDate, ct: ct);
        if (!available)
            return ServiceResult<BookingDto>.Fail("Sitter is not available for the selected dates.");

        var durationUnits = category.IsOvernight
            ? Math.Max(1, request.EndDate.DayNumber - request.StartDate.DayNumber)
            : 1;

        var booking = new Booking
        {
            CustomerId = customerId,
            ProviderId = request.ProviderId,
            ServiceCategoryId = request.ServiceCategoryId,
            Status = BookingStatus.Requested,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            DurationUnits = durationUnits,
            OwnerNotes = request.OwnerNotes,
            BookingPets = pets.Select(p => new BookingPet { PetId = p.Id }).ToList()
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync(ct);

        await NotifyAsync(provider.AppUserId, NotificationType.BookingRequested,
            "New booking request", "طلب حجز جديد",
            $"You have a new {category.NameEn} request.", $"لديك طلب {category.NameAr} جديد.", booking.Id, ct);

        return ServiceResult<BookingDto>.Ok(await ToDtoAsync(booking.Id, ct));
    }

    public async Task<ServiceResult<BookingDto>> AcceptAsync(int providerId, int bookingId, CancellationToken ct = default)
    {
        var booking = await LoadForProviderAsync(providerId, bookingId, ct);
        if (booking is null) return ServiceResult<BookingDto>.Fail("Booking not found.");
        if (booking.Status != BookingStatus.Requested) return ServiceResult<BookingDto>.Fail("Booking is not in a requestable state.");

        var sitterService = await _db.SitterServices
            .FirstAsync(s => s.ProviderId == providerId && s.ServiceCategoryId == booking.ServiceCategoryId, ct);

        var extraPetCount = Math.Max(0, booking.BookingPets.Count - 1);
        var price = await _pricing.CalculateAsync(sitterService.Rate, sitterService.ExtraPetFee, extraPetCount, booking.DurationUnits, ct);

        booking.BaseRate = price.BaseRate;
        booking.ExtraPetFeeTotal = price.ExtraPetFeeTotal;
        booking.SubTotal = price.SubTotal;
        booking.PlatformCommissionRate = price.PlatformCommissionRate;
        booking.PlatformCommissionAmount = price.PlatformCommissionAmount;
        booking.VatRate = price.VatRate;
        booking.VatAmount = price.VatAmount;
        booking.TotalAmount = price.TotalAmount;
        booking.SitterPayoutAmount = price.SitterPayoutAmount;

        booking.Status = BookingStatus.Accepted;
        booking.RespondedAtUtc = DateTime.UtcNow;

        _db.Payments.Add(new Payment { BookingId = booking.Id, Amount = booking.TotalAmount, Status = PaymentStatus.Pending });

        await _db.SaveChangesAsync(ct);

        var customerUserId = await _db.Customers.Where(c => c.Id == booking.CustomerId).Select(c => c.AppUserId).FirstAsync(ct);
        await NotifyAsync(customerUserId, NotificationType.BookingAccepted,
            "Booking accepted", "تم قبول الحجز",
            "Your sitter accepted the request. Complete payment to confirm.", "قبل مقدم الرعاية طلبك. أكمل الدفع للتأكيد.", booking.Id, ct);

        return ServiceResult<BookingDto>.Ok(await ToDtoAsync(booking.Id, ct));
    }

    public async Task<ServiceResult<BookingDto>> DeclineAsync(int providerId, int bookingId, string reason, CancellationToken ct = default)
    {
        var booking = await LoadForProviderAsync(providerId, bookingId, ct);
        if (booking is null) return ServiceResult<BookingDto>.Fail("Booking not found.");
        if (booking.Status != BookingStatus.Requested) return ServiceResult<BookingDto>.Fail("Booking is not in a requestable state.");

        booking.Status = BookingStatus.Declined;
        booking.DeclineReason = reason;
        booking.RespondedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var customerUserId = await _db.Customers.Where(c => c.Id == booking.CustomerId).Select(c => c.AppUserId).FirstAsync(ct);
        await NotifyAsync(customerUserId, NotificationType.BookingDeclined,
            "Booking declined", "تم رفض الحجز", reason, reason, booking.Id, ct);

        return ServiceResult<BookingDto>.Ok(await ToDtoAsync(booking.Id, ct));
    }

    /// <summary>Called by PaymentController once the gateway capture succeeds.</summary>
    public async Task<ServiceResult<BookingDto>> ConfirmAfterPaymentAsync(int bookingId, CancellationToken ct = default)
    {
        var booking = await _db.Bookings.Include(b => b.BookingPets).FirstOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null) return ServiceResult<BookingDto>.Fail("Booking not found.");
        if (booking.Status != BookingStatus.Accepted) return ServiceResult<BookingDto>.Fail("Booking must be accepted before confirming payment.");

        booking.Status = BookingStatus.Confirmed;
        booking.ConfirmedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var providerUserId = await _db.Providers.Where(p => p.Id == booking.ProviderId).Select(p => p.AppUserId).FirstAsync(ct);
        await NotifyAsync(providerUserId, NotificationType.BookingConfirmed,
            "Booking confirmed", "تم تأكيد الحجز",
            "Payment received. The booking is confirmed.", "تم استلام الدفعة. تم تأكيد الحجز.", booking.Id, ct);

        return ServiceResult<BookingDto>.Ok(await ToDtoAsync(booking.Id, ct));
    }

    public async Task<ServiceResult<BookingDto>> StartAsync(int providerId, int bookingId, CancellationToken ct = default)
    {
        var booking = await LoadForProviderAsync(providerId, bookingId, ct);
        if (booking is null) return ServiceResult<BookingDto>.Fail("Booking not found.");
        if (booking.Status != BookingStatus.Confirmed) return ServiceResult<BookingDto>.Fail("Booking must be confirmed before it can start.");

        booking.Status = BookingStatus.InProgress;
        booking.StartedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return ServiceResult<BookingDto>.Ok(await ToDtoAsync(booking.Id, ct));
    }

    public async Task<ServiceResult<BookingDto>> CompleteAsync(int providerId, int bookingId, CancellationToken ct = default)
    {
        var booking = await LoadForProviderAsync(providerId, bookingId, ct);
        if (booking is null) return ServiceResult<BookingDto>.Fail("Booking not found.");
        if (booking.Status is not (BookingStatus.InProgress or BookingStatus.Confirmed))
            return ServiceResult<BookingDto>.Fail("Booking must be confirmed or in progress to complete.");

        booking.Status = BookingStatus.Completed;
        booking.CompletedAtUtc = DateTime.UtcNow;

        var provider = await _db.Providers.FirstAsync(p => p.Id == providerId, ct);
        provider.CompletedBookingsCount++;

        _db.Payouts.Add(new Payout
        {
            ProviderId = providerId,
            BookingId = booking.Id,
            Amount = booking.SitterPayoutAmount,
            DestinationIban = provider.PayoutIban,
            Status = PayoutStatus.Pending
        });

        await _db.SaveChangesAsync(ct);

        var customerUserId = await _db.Customers.Where(c => c.Id == booking.CustomerId).Select(c => c.AppUserId).FirstAsync(ct);
        await NotifyAsync(customerUserId, NotificationType.BookingCompleted,
            "Booking completed", "اكتمل الحجز",
            "Your booking is complete. Leave a review!", "اكتمل حجزك. لا تنسَ ترك تقييم!", booking.Id, ct);

        return ServiceResult<BookingDto>.Ok(await ToDtoAsync(booking.Id, ct));
    }

    public async Task<ServiceResult<BookingDto>> CancelAsync(int appUserId, UserRole role, int bookingId, string reason, CancellationToken ct = default)
    {
        var booking = await _db.Bookings
            .Include(b => b.Customer)
            .Include(b => b.Provider)
            .FirstOrDefaultAsync(b => b.Id == bookingId, ct);

        if (booking is null) return ServiceResult<BookingDto>.Fail("Booking not found.");

        var isOwner = role == UserRole.Customer && booking.Customer.AppUserId == appUserId;
        var isSitter = role == UserRole.Provider && booking.Provider.AppUserId == appUserId;
        if (!isOwner && !isSitter) return ServiceResult<BookingDto>.Fail("Not authorized for this booking.");

        if (booking.Status is BookingStatus.Completed or BookingStatus.Cancelled or BookingStatus.Declined)
            return ServiceResult<BookingDto>.Fail("Booking can no longer be cancelled.");

        booking.Status = BookingStatus.Cancelled;
        booking.CancellationReason = reason;
        booking.CancelledAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var notifyUserId = isOwner ? booking.Provider.AppUserId : booking.Customer.AppUserId;
        await NotifyAsync(notifyUserId, NotificationType.BookingCancelled,
            "Booking cancelled", "تم إلغاء الحجز", reason, reason, booking.Id, ct);

        return ServiceResult<BookingDto>.Ok(await ToDtoAsync(booking.Id, ct));
    }

    public async Task<ServiceResult<ReportCardDto>> AddReportCardAsync(int providerId, int bookingId, ReportCardRequest request, CancellationToken ct = default)
    {
        var booking = await LoadForProviderAsync(providerId, bookingId, ct);
        if (booking is null) return ServiceResult<ReportCardDto>.Fail("Booking not found.");
        if (booking.Status != BookingStatus.InProgress) return ServiceResult<ReportCardDto>.Fail("Booking must be in progress.");

        var card = new BookingReportCard
        {
            BookingId = bookingId,
            IsCheckEvent = false,
            PhotoUrl = request.PhotoUrl,
            Notes = request.Notes,
            Latitude = request.Latitude,
            Longitude = request.Longitude
        };
        _db.BookingReportCards.Add(card);
        await _db.SaveChangesAsync(ct);

        var customerUserId = await _db.Customers.Where(c => c.Id == booking.CustomerId).Select(c => c.AppUserId).FirstAsync(ct);
        await NotifyAsync(customerUserId, NotificationType.ReportCardPosted,
            "New report card", "تقرير جديد",
            "Your sitter posted a new update.", "نشر مقدم الرعاية تحديثاً جديداً.", booking.Id, ct);

        return ServiceResult<ReportCardDto>.Ok(ToReportCardDto(card));
    }

    public async Task<ServiceResult<ReportCardDto>> AddCheckEventAsync(int providerId, int bookingId, CheckEventRequest request, CancellationToken ct = default)
    {
        var booking = await LoadForProviderAsync(providerId, bookingId, ct);
        if (booking is null) return ServiceResult<ReportCardDto>.Fail("Booking not found.");
        if (booking.Status is not (BookingStatus.Confirmed or BookingStatus.InProgress))
            return ServiceResult<ReportCardDto>.Fail("Booking must be confirmed or in progress.");

        var card = new BookingReportCard
        {
            BookingId = bookingId,
            IsCheckEvent = true,
            IsCheckOut = request.IsCheckOut,
            PhotoUrl = request.PhotoUrl,
            Notes = request.Notes,
            Latitude = request.Latitude,
            Longitude = request.Longitude
        };
        _db.BookingReportCards.Add(card);

        if (!request.IsCheckOut && booking.Status == BookingStatus.Confirmed)
        {
            booking.Status = BookingStatus.InProgress;
            booking.StartedAtUtc = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);

        var customerUserId = await _db.Customers.Where(c => c.Id == booking.CustomerId).Select(c => c.AppUserId).FirstAsync(ct);
        var type = request.IsCheckOut ? NotificationType.CheckOut : NotificationType.CheckIn;
        await NotifyAsync(customerUserId, type,
            request.IsCheckOut ? "Sitter checked out" : "Sitter checked in",
            request.IsCheckOut ? "غادر مقدم الرعاية" : "وصل مقدم الرعاية",
            null, null, booking.Id, ct);

        return ServiceResult<ReportCardDto>.Ok(ToReportCardDto(card));
    }

    public async Task<List<SitterSearchResultDto>> SearchSittersAsync(int serviceCategoryId, string? city, DateOnly? startDate, DateOnly? endDate, CancellationToken ct = default)
    {
        var query = _db.SitterServices
            .Include(s => s.Provider)
            .Where(s => s.ServiceCategoryId == serviceCategoryId && s.IsActive
                        && s.Provider.IsApproved && !s.Provider.AppUser.IsBlocked);

        if (!string.IsNullOrWhiteSpace(city))
            query = query.Where(s => s.Provider.City == city);

        var results = await query
            .Select(s => new SitterSearchResultDto(
                s.ProviderId, s.Provider.FullName, s.Provider.ProfilePhotoUrl, s.Provider.City,
                s.Provider.AverageRating, s.Provider.ReviewCount, s.Provider.CompletedBookingsCount,
                s.Rate, s.ExtraPetFee, s.Provider.CancellationPolicy, s.Provider.IsOnline))
            .ToListAsync(ct);

        if (startDate.HasValue && endDate.HasValue)
        {
            var filtered = new List<SitterSearchResultDto>();
            foreach (var r in results)
            {
                if (await _availability.IsAvailableAsync(r.ProviderId, startDate.Value, endDate.Value, ct: ct))
                    filtered.Add(r);
            }
            return filtered;
        }

        return results;
    }

    public async Task<BookingDto> ToDtoAsync(int bookingId, CancellationToken ct = default)
    {
        var b = await _db.Bookings
            .Include(x => x.Customer)
            .Include(x => x.Provider)
            .Include(x => x.ServiceCategory)
            .Include(x => x.BookingPets).ThenInclude(bp => bp.Pet)
            .FirstAsync(x => x.Id == bookingId, ct);

        return new BookingDto(
            b.Id, b.CustomerId, b.Customer.FullName, b.ProviderId, b.Provider.FullName,
            b.ServiceCategoryId, b.ServiceCategory.NameEn, b.ServiceCategory.NameAr,
            b.Status, b.StartDate, b.EndDate, b.StartTime, b.EndTime, b.DurationUnits,
            b.BookingPets.Select(bp => bp.Pet.Name).ToList(),
            b.OwnerNotes, b.DeclineReason, b.CancellationReason,
            new PriceBreakdownDto(b.BaseRate, b.ExtraPetFeeTotal, b.SubTotal, b.PlatformCommissionAmount, b.VatRate, b.VatAmount, b.TotalAmount, b.SitterPayoutAmount),
            b.RequestedAtUtc, b.RespondedAtUtc, b.ConfirmedAtUtc, b.CompletedAtUtc, b.CancelledAtUtc);
    }

    private async Task<Booking?> LoadForProviderAsync(int providerId, int bookingId, CancellationToken ct)
    {
        return await _db.Bookings
            .Include(b => b.BookingPets)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.ProviderId == providerId, ct);
    }

    private static ReportCardDto ToReportCardDto(BookingReportCard c) =>
        new(c.Id, c.IsCheckEvent, c.IsCheckOut, c.PhotoUrl, c.Notes, c.Latitude, c.Longitude, c.CreatedAtUtc);

    private async Task NotifyAsync(int appUserId, NotificationType type, string titleEn, string titleAr, string? bodyEn, string? bodyAr, int? bookingId, CancellationToken ct)
    {
        _db.Notifications.Add(new Notification
        {
            AppUserId = appUserId,
            Type = type,
            TitleEn = titleEn,
            TitleAr = titleAr,
            BodyEn = bodyEn,
            BodyAr = bodyAr,
            RelatedBookingId = bookingId
        });
        await _db.SaveChangesAsync(ct);
        await _push.SendAsync(appUserId, titleEn, titleAr, bodyEn, bodyAr, ct);
    }
}
