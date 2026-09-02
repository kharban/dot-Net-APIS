using Aleefi.Api.Application;
using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Application.Services;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>Provider (pet sitter) self-service profile, KYC, availability, and service rates.</summary>
[ApiController]
[Route("api/v1/provider")]
[Authorize(Roles = "Provider")]
public class ProviderController : ControllerBase
{
    private readonly AleefiDbContext _db;
    private readonly AvailabilityService _availability;

    public ProviderController(AleefiDbContext db, AvailabilityService availability)
    {
        _db = db;
        _availability = availability;
    }

    private Task<Provider?> GetProviderAsync(CancellationToken ct) =>
        _db.Providers
            .Include(p => p.HomePhotos)
            .Include(p => p.Services).ThenInclude(s => s.ServiceCategory)
            .FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);

    [HttpGet("me")]
    public async Task<ActionResult<ProviderProfileDto>> GetMe(CancellationToken ct)
    {
        var p = await GetProviderAsync(ct);
        if (p is null) return NotFound();
        return Ok(ToDto(p));
    }

    [HttpPut("me")]
    public async Task<ActionResult<ProviderProfileDto>> UpdateMe([FromBody] UpdateProviderProfileRequest request, CancellationToken ct)
    {
        var p = await GetProviderAsync(ct);
        if (p is null) return NotFound();

        p.FullName = request.FullName;
        p.ProfilePhotoUrl = request.ProfilePhotoUrl;
        p.BioEn = request.BioEn;
        p.BioAr = request.BioAr;
        p.City = request.City;
        p.ServiceArea = request.ServiceArea;
        if (request.Latitude.HasValue) p.Latitude = request.Latitude;
        if (request.Longitude.HasValue) p.Longitude = request.Longitude;
        if (request.ServiceRadiusKm.HasValue) p.ServiceRadiusKm = request.ServiceRadiusKm.Value;
        if (request.CancellationPolicy.HasValue) p.CancellationPolicy = request.CancellationPolicy.Value;
        p.PayoutIban = request.PayoutIban;
        p.PayoutBankName = request.PayoutBankName;

        await _db.SaveChangesAsync(ct);
        return Ok(ToDto(p));
    }

    /// <summary>Submits KYC (National ID/Iqama + document) for admin review. Requires age 18+.</summary>
    [HttpPost("kyc")]
    public async Task<IActionResult> SubmitKyc([FromBody] SubmitKycRequest request, CancellationToken ct)
    {
        var age = DateTime.UtcNow.Year - request.DateOfBirth.Year;
        if (request.DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-age))) age--;
        if (age < 18) return BadRequest("Sitters must be at least 18 years old.");

        var user = await _db.AppUsers.Include(u => u.Provider).FirstAsync(u => u.Id == User.GetUserId(), ct);
        if (user.Provider is null) return NotFound();

        user.DateOfBirth = request.DateOfBirth;
        user.Provider.NationalIdOrIqama = request.NationalIdOrIqama;
        user.Provider.IdDocumentUrl = request.IdDocumentUrl;
        user.Provider.VerificationStatus = VerificationStatus.Pending;
        user.Provider.VerificationRejectionReason = null;

        await _db.SaveChangesAsync(ct);
        return Ok(new { user.Provider.VerificationStatus });
    }

    [HttpPost("online-toggle")]
    public async Task<IActionResult> ToggleOnline([FromQuery] bool online, CancellationToken ct)
    {
        var p = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (p is null) return NotFound();
        if (!p.IsApproved) return BadRequest("Provider is not approved yet.");
        p.IsOnline = online;
        await _db.SaveChangesAsync(ct);
        return Ok(new { p.IsOnline });
    }

    [HttpPost("home-photos")]
    public async Task<IActionResult> AddHomePhoto([FromBody] AddHomePhotoRequest request, CancellationToken ct)
    {
        var p = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (p is null) return NotFound();
        _db.ProviderHomePhotos.Add(new ProviderHomePhoto { ProviderId = p.Id, PhotoUrl = request.PhotoUrl, SortOrder = request.SortOrder });
        await _db.SaveChangesAsync(ct);
        return Ok();
    }

    [HttpDelete("home-photos/{photoId:int}")]
    public async Task<IActionResult> RemoveHomePhoto(int photoId, CancellationToken ct)
    {
        var p = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (p is null) return NotFound();
        var photo = await _db.ProviderHomePhotos.FirstOrDefaultAsync(h => h.Id == photoId && h.ProviderId == p.Id, ct);
        if (photo is null) return NotFound();
        _db.ProviderHomePhotos.Remove(photo);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Sets/updates the sitter's rate and extra-pet fee for a service category.</summary>
    [HttpPost("services")]
    public async Task<ActionResult<SitterServiceDto>> UpsertService([FromBody] UpsertSitterServiceRequest request, CancellationToken ct)
    {
        var p = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (p is null) return NotFound();

        var category = await _db.ServiceCategories.FirstOrDefaultAsync(c => c.Id == request.ServiceCategoryId, ct);
        if (category is null) return BadRequest("Unknown service category.");

        var svc = await _db.SitterServices.FirstOrDefaultAsync(s => s.ProviderId == p.Id && s.ServiceCategoryId == request.ServiceCategoryId, ct);
        if (svc is null)
        {
            svc = new SitterService { ProviderId = p.Id, ServiceCategoryId = request.ServiceCategoryId };
            _db.SitterServices.Add(svc);
        }
        svc.Rate = request.Rate;
        svc.ExtraPetFee = request.ExtraPetFee;
        svc.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        return Ok(new SitterServiceDto(category.Id, category.NameEn, category.NameAr, svc.Rate, svc.ExtraPetFee, svc.IsActive));
    }

    [HttpPost("availability")]
    public async Task<IActionResult> SetAvailability([FromBody] SetAvailabilityRequest request, CancellationToken ct)
    {
        var p = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (p is null) return NotFound();
        await _availability.SetAvailabilityAsync(p.Id, request.Date, request.IsAvailable, request.Note, ct);
        return Ok();
    }

    [HttpGet("availability")]
    public async Task<ActionResult<List<AvailabilitySlotDto>>> GetAvailability([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct)
    {
        var p = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (p is null) return NotFound();
        var slots = await _db.AvailabilitySlots
            .Where(s => s.ProviderId == p.Id && s.Date >= from && s.Date <= to)
            .Select(s => new AvailabilitySlotDto(s.Date, s.IsAvailable, s.Note))
            .ToListAsync(ct);
        return Ok(slots);
    }

    /// <summary>Public read of a sitter's profile — used by customers browsing search results.</summary>
    [HttpGet("{providerId:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ProviderProfileDto>> GetPublicProfile(int providerId, CancellationToken ct)
    {
        var p = await _db.Providers
            .Include(x => x.HomePhotos)
            .Include(x => x.Services).ThenInclude(s => s.ServiceCategory)
            .FirstOrDefaultAsync(x => x.Id == providerId && x.IsApproved, ct);
        if (p is null) return NotFound();
        return Ok(ToDto(p));
    }

    private static ProviderProfileDto ToDto(Provider p) => new(
        p.Id, p.FullName, p.ProfilePhotoUrl, p.BioEn, p.BioAr, p.City, p.ServiceArea, p.ServiceRadiusKm,
        p.VerificationStatus, p.IsApproved, p.IsOnline, p.CancellationPolicy, p.PayoutIban, p.PayoutBankName,
        p.AverageRating, p.ReviewCount, p.CompletedBookingsCount,
        p.HomePhotos.OrderBy(h => h.SortOrder).Select(h => h.PhotoUrl).ToList(),
        p.Services.Where(s => s.IsActive).Select(s => new SitterServiceDto(s.ServiceCategoryId, s.ServiceCategory.NameEn, s.ServiceCategory.NameAr, s.Rate, s.ExtraPetFee, s.IsActive)).ToList());
}
