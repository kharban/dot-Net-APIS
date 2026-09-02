using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Application.Services;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Admin visibility into all bookings across the platform.</summary>
[ApiController]
[Route("api/v1/admin/bookings")]
[Authorize(Roles = "Admin")]
public class AdminBookingController : ControllerBase
{
    private readonly AleefiDbContext _db;
    private readonly BookingService _bookings;

    public AdminBookingController(AleefiDbContext db, BookingService bookings)
    {
        _db = db;
        _bookings = bookings;
    }

    [HttpGet]
    public async Task<ActionResult<List<AdminBookingListItemDto>>> GetAll([FromQuery] BookingStatus? status, CancellationToken ct)
    {
        var query = _db.Bookings.Include(b => b.Customer).Include(b => b.Provider).Include(b => b.ServiceCategory).AsQueryable();
        if (status.HasValue) query = query.Where(b => b.Status == status);

        var items = await query
            .OrderByDescending(b => b.RequestedAtUtc)
            .Select(b => new AdminBookingListItemDto(b.Id, b.Customer.FullName, b.Provider.FullName, b.ServiceCategory.NameEn, b.Status, b.StartDate, b.EndDate, b.TotalAmount, b.RequestedAtUtc))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookingDto>> GetOne(int id, CancellationToken ct)
    {
        if (!await _db.Bookings.AnyAsync(b => b.Id == id, ct)) return NotFound();
        return Ok(await _bookings.ToDtoAsync(id, ct));
    }
}
