using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Application.Interfaces;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Admin management of Providers: listing, KYC review, and approve/block.</summary>
[ApiController]
[Route("api/v1/admin/providers")]
[Authorize(Roles = "Admin")]
public class AdminProviderController : ControllerBase
{
    private readonly AleefiDbContext _db;
    private readonly IPushNotificationSender _push;

    public AdminProviderController(AleefiDbContext db, IPushNotificationSender push)
    {
        _db = db;
        _push = push;
    }

    [HttpGet]
    public async Task<ActionResult<List<AdminProviderListItemDto>>> GetAll([FromQuery] VerificationStatus? verificationStatus, [FromQuery] string? search, CancellationToken ct)
    {
        var query = _db.Providers.Include(p => p.AppUser).AsQueryable();
        if (verificationStatus.HasValue) query = query.Where(p => p.VerificationStatus == verificationStatus);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.FullName.Contains(search) || p.AppUser.PhoneNumber.Contains(search));

        var items = await query
            .Select(p => new AdminProviderListItemDto(p.Id, p.FullName, p.AppUser.PhoneNumber, p.City, p.VerificationStatus, p.IsApproved, p.AppUser.IsBlocked, p.AverageRating, p.AppUser.CreatedAtUtc))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProviderProfileDto>> GetOne(int id, CancellationToken ct)
    {
        var p = await _db.Providers
            .Include(x => x.HomePhotos)
            .Include(x => x.Services).ThenInclude(s => s.ServiceCategory)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return NotFound();

        return Ok(new ProviderProfileDto(
            p.Id, p.FullName, p.ProfilePhotoUrl, p.BioEn, p.BioAr, p.City, p.ServiceArea, p.ServiceRadiusKm,
            p.VerificationStatus, p.IsApproved, p.IsOnline, p.CancellationPolicy, p.PayoutIban, p.PayoutBankName,
            p.AverageRating, p.ReviewCount, p.CompletedBookingsCount,
            p.HomePhotos.OrderBy(h => h.SortOrder).Select(h => h.PhotoUrl).ToList(),
            p.Services.Select(s => new SitterServiceDto(s.ServiceCategoryId, s.ServiceCategory.NameEn, s.ServiceCategory.NameAr, s.Rate, s.ExtraPetFee, s.IsActive)).ToList()));
    }

    /// <summary>Reviews a submitted KYC packet: approve (also flips IsApproved) or reject with a reason.</summary>
    [HttpPost("{id:int}/kyc-review")]
    public async Task<IActionResult> ReviewKyc(int id, [FromBody] KycReviewRequest request, CancellationToken ct)
    {
        var provider = await _db.Providers.Include(p => p.AppUser).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (provider is null) return NotFound();
        if (provider.VerificationStatus != VerificationStatus.Pending) return BadRequest("No pending KYC submission for this provider.");

        provider.VerificationStatus = request.Approve ? VerificationStatus.Approved : VerificationStatus.Rejected;
        provider.VerificationRejectionReason = request.Approve ? null : request.RejectionReason;
        provider.VerificationReviewedAtUtc = DateTime.UtcNow;
        if (request.Approve) provider.IsApproved = true;

        await _db.SaveChangesAsync(ct);

        _db.Notifications.Add(new Notification
        {
            AppUserId = provider.AppUserId,
            Type = request.Approve ? NotificationType.KycApproved : NotificationType.KycRejected,
            TitleEn = request.Approve ? "Verification approved" : "Verification rejected",
            TitleAr = request.Approve ? "تم قبول التحقق" : "تم رفض التحقق",
            BodyEn = request.Approve ? "You can now go online and accept bookings." : request.RejectionReason,
            BodyAr = request.Approve ? "يمكنك الآن الظهور كمتاح وقبول الحجوزات." : request.RejectionReason
        });
        await _db.SaveChangesAsync(ct);
        await _push.SendAsync(provider.AppUserId, "Verification update", "تحديث التحقق", null, null, ct);

        return Ok(new { provider.VerificationStatus, provider.IsApproved });
    }

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> SetApproved(int id, [FromQuery] bool approved, CancellationToken ct)
    {
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (provider is null) return NotFound();
        provider.IsApproved = approved;
        await _db.SaveChangesAsync(ct);
        return Ok(new { provider.IsApproved });
    }

    [HttpPost("{id:int}/block")]
    public async Task<IActionResult> Block(int id, [FromBody] BlockUserRequest request, CancellationToken ct)
    {
        var provider = await _db.Providers.Include(p => p.AppUser).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (provider is null) return NotFound();
        provider.AppUser.IsBlocked = request.Block;
        if (request.Block) provider.IsOnline = false;
        await _db.SaveChangesAsync(ct);
        return Ok(new { provider.AppUser.IsBlocked });
    }
}
