using Aleefi.Api.Application;
using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>The signed-in user's in-app notification feed.</summary>
[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public class NotificationController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public NotificationController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<NotificationDto>>> GetAll(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var items = await _db.Notifications
            .Where(n => n.AppUserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(200)
            .Select(n => new NotificationDto(n.Id, n.Type, n.TitleEn, n.TitleAr, n.BodyEn, n.BodyAr, n.RelatedBookingId, n.IsRead, n.CreatedAtUtc))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var n = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.AppUserId == userId, ct);
        if (n is null) return NotFound();
        n.IsRead = true;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        var userId = User.GetUserId();
        await _db.Notifications.Where(n => n.AppUserId == userId && !n.IsRead).ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), ct);
        return NoContent();
    }
}
