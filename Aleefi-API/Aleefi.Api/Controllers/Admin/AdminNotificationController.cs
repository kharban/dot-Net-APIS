using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Application.Interfaces;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Admin push/notification composer — broadcasts to all users or one role.</summary>
[ApiController]
[Route("api/v1/admin/notifications")]
[Authorize(Roles = "Admin")]
public class AdminNotificationController : ControllerBase
{
    private readonly AleefiDbContext _db;
    private readonly IPushNotificationSender _push;

    public AdminNotificationController(AleefiDbContext db, IPushNotificationSender push)
    {
        _db = db;
        _push = push;
    }

    [HttpPost("broadcast")]
    public async Task<IActionResult> Broadcast([FromBody] BroadcastNotificationRequest request, CancellationToken ct)
    {
        var query = _db.AppUsers.Where(u => u.IsActive && !u.IsBlocked);
        if (request.TargetRole.HasValue) query = query.Where(u => u.Role == request.TargetRole);

        var userIds = await query.Select(u => u.Id).ToListAsync(ct);

        foreach (var userId in userIds)
        {
            _db.Notifications.Add(new Notification
            {
                AppUserId = userId,
                Type = NotificationType.General,
                TitleEn = request.TitleEn,
                TitleAr = request.TitleAr,
                BodyEn = request.BodyEn,
                BodyAr = request.BodyAr
            });
        }
        await _db.SaveChangesAsync(ct);

        foreach (var userId in userIds)
            await _push.SendAsync(userId, request.TitleEn, request.TitleAr, request.BodyEn, request.BodyAr, ct);

        return Ok(new { Recipients = userIds.Count });
    }
}
