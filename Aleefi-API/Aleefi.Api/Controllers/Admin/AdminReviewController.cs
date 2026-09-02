using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Admin moderation of customer reviews (hide/unhide).</summary>
[ApiController]
[Route("api/v1/admin/reviews")]
[Authorize(Roles = "Admin")]
public class AdminReviewController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public AdminReviewController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<ReviewDto>>> GetAll([FromQuery] bool? hidden, CancellationToken ct)
    {
        var query = _db.Reviews.Include(r => r.Customer).AsQueryable();
        if (hidden.HasValue) query = query.Where(r => r.IsHidden == hidden);

        var items = await query.OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new ReviewDto(r.Id, r.BookingId, r.ProviderId, r.Customer.FullName, r.Rating, r.Comment, r.ProviderReply, r.CreatedAtUtc))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("{id:int}/hide")]
    public async Task<IActionResult> SetHidden(int id, [FromQuery] bool hidden, CancellationToken ct)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (review is null) return NotFound();
        review.IsHidden = hidden;
        await _db.SaveChangesAsync(ct);
        return Ok(new { review.IsHidden });
    }
}
