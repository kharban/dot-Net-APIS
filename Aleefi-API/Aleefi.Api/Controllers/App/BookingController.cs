using Aleefi.Api.Application;
using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Application.Services;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>Search for sitters and drive the booking lifecycle for both Customers and Providers.</summary>
[ApiController]
[Route("api/v1/bookings")]
[Authorize]
public class BookingController : ControllerBase
{
    private readonly AleefiDbContext _db;
    private readonly BookingService _bookings;

    public BookingController(AleefiDbContext db, BookingService bookings)
    {
        _db = db;
        _bookings = bookings;
    }

    /// <summary>Searches approved, active sitters offering a service category, optionally filtered by city/dates.</summary>
    [HttpGet("search")]
    [AllowAnonymous]
    public async Task<ActionResult<List<SitterSearchResultDto>>> Search(
        [FromQuery] int serviceCategoryId, [FromQuery] string? city, [FromQuery] DateOnly? startDate, [FromQuery] DateOnly? endDate, CancellationToken ct)
    {
        return Ok(await _bookings.SearchSittersAsync(serviceCategoryId, city, startDate, endDate, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookingDto>> GetOne(int id, CancellationToken ct)
    {
        var exists = await _db.Bookings.AnyAsync(b => b.Id == id, ct);
        if (!exists) return NotFound();
        return Ok(await _bookings.ToDtoAsync(id, ct));
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<BookingDto>>> GetMine(CancellationToken ct)
    {
        var userId = User.GetUserId();
        List<int> ids;
        if (User.IsInRole("Customer"))
        {
            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.AppUserId == userId, ct);
            if (customer is null) return Ok(new List<BookingDto>());
            ids = await _db.Bookings.Where(b => b.CustomerId == customer.Id).OrderByDescending(b => b.RequestedAtUtc).Select(b => b.Id).ToListAsync(ct);
        }
        else
        {
            var provider = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == userId, ct);
            if (provider is null) return Ok(new List<BookingDto>());
            ids = await _db.Bookings.Where(b => b.ProviderId == provider.Id).OrderByDescending(b => b.RequestedAtUtc).Select(b => b.Id).ToListAsync(ct);
        }

        var result = new List<BookingDto>();
        foreach (var id in ids) result.Add(await _bookings.ToDtoAsync(id, ct));
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<BookingDto>> Create([FromBody] CreateBookingRequest request, CancellationToken ct)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.AppUserId == User.GetUserId(), ct);
        if (customer is null) return NotFound("Customer profile not found.");

        var result = await _bookings.CreateAsync(customer.Id, request, ct);
        return result.Success ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpPost("{id:int}/accept")]
    [Authorize(Roles = "Provider")]
    public async Task<ActionResult<BookingDto>> Accept(int id, CancellationToken ct)
    {
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (provider is null) return NotFound();
        var result = await _bookings.AcceptAsync(provider.Id, id, ct);
        return result.Success ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpPost("{id:int}/decline")]
    [Authorize(Roles = "Provider")]
    public async Task<ActionResult<BookingDto>> Decline(int id, [FromBody] DeclineBookingRequest request, CancellationToken ct)
    {
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (provider is null) return NotFound();
        var result = await _bookings.DeclineAsync(provider.Id, id, request.Reason, ct);
        return result.Success ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpPost("{id:int}/start")]
    [Authorize(Roles = "Provider")]
    public async Task<ActionResult<BookingDto>> Start(int id, CancellationToken ct)
    {
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (provider is null) return NotFound();
        var result = await _bookings.StartAsync(provider.Id, id, ct);
        return result.Success ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = "Provider")]
    public async Task<ActionResult<BookingDto>> Complete(int id, CancellationToken ct)
    {
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (provider is null) return NotFound();
        var result = await _bookings.CompleteAsync(provider.Id, id, ct);
        return result.Success ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<BookingDto>> Cancel(int id, [FromBody] CancelBookingRequest request, CancellationToken ct)
    {
        var role = User.IsInRole("Customer") ? UserRole.Customer : UserRole.Provider;
        var result = await _bookings.CancelAsync(User.GetUserId(), role, id, request.Reason, ct);
        return result.Success ? Ok(result.Value) : BadRequest(result.Error);
    }

    /// <summary>Sitter posts a daily report card (photo + notes) for Boarding/Daycare/House-Sitting.</summary>
    [HttpPost("{id:int}/report-card")]
    [Authorize(Roles = "Provider")]
    public async Task<ActionResult<ReportCardDto>> AddReportCard(int id, [FromBody] ReportCardRequest request, CancellationToken ct)
    {
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (provider is null) return NotFound();
        var result = await _bookings.AddReportCardAsync(provider.Id, id, request, ct);
        return result.Success ? Ok(result.Value) : BadRequest(result.Error);
    }

    /// <summary>Sitter check-in/check-out with GPS + photo for Walks/Drop-Ins.</summary>
    [HttpPost("{id:int}/check-event")]
    [Authorize(Roles = "Provider")]
    public async Task<ActionResult<ReportCardDto>> AddCheckEvent(int id, [FromBody] CheckEventRequest request, CancellationToken ct)
    {
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (provider is null) return NotFound();
        var result = await _bookings.AddCheckEventAsync(provider.Id, id, request, ct);
        return result.Success ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpGet("{id:int}/report-cards")]
    public async Task<ActionResult<List<ReportCardDto>>> GetReportCards(int id, CancellationToken ct)
    {
        var cards = await _db.BookingReportCards
            .Where(c => c.BookingId == id)
            .OrderBy(c => c.CreatedAtUtc)
            .Select(c => new ReportCardDto(c.Id, c.IsCheckEvent, c.IsCheckOut, c.PhotoUrl, c.Notes, c.Latitude, c.Longitude, c.CreatedAtUtc))
            .ToListAsync(ct);
        return Ok(cards);
    }
}
