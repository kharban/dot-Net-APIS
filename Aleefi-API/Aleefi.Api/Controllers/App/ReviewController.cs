using Aleefi.Api.Application;
using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>Customer reviews of Providers after a completed booking, plus the sitter's public reply.</summary>
[ApiController]
[Route("api/v1/reviews")]
[Authorize]
public class ReviewController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public ReviewController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet("provider/{providerId:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<List<ReviewDto>>> GetForProvider(int providerId, CancellationToken ct)
    {
        var reviews = await _db.Reviews
            .Where(r => r.ProviderId == providerId && !r.IsHidden)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new ReviewDto(r.Id, r.BookingId, r.ProviderId, r.Customer.FullName, r.Rating, r.Comment, r.ProviderReply, r.CreatedAtUtc))
            .ToListAsync(ct);
        return Ok(reviews);
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<ReviewDto>> Create([FromBody] CreateReviewRequest request, CancellationToken ct)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.AppUserId == User.GetUserId(), ct);
        if (customer is null) return NotFound();

        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == request.BookingId && b.CustomerId == customer.Id, ct);
        if (booking is null) return NotFound("Booking not found.");
        if (booking.Status != BookingStatus.Completed) return BadRequest("Only completed bookings can be reviewed.");
        if (await _db.Reviews.AnyAsync(r => r.BookingId == booking.Id, ct)) return BadRequest("This booking has already been reviewed.");

        var review = new Review
        {
            BookingId = booking.Id,
            CustomerId = customer.Id,
            ProviderId = booking.ProviderId,
            Rating = request.Rating,
            Comment = request.Comment
        };
        _db.Reviews.Add(review);

        var provider = await _db.Providers.FirstAsync(p => p.Id == booking.ProviderId, ct);
        var allRatings = await _db.Reviews.Where(r => r.ProviderId == provider.Id && !r.IsHidden).Select(r => r.Rating).ToListAsync(ct);
        allRatings.Add(request.Rating);
        provider.AverageRating = Math.Round(allRatings.Average(), 2);
        provider.ReviewCount = allRatings.Count;

        await _db.SaveChangesAsync(ct);

        _db.Notifications.Add(new Notification
        {
            AppUserId = provider.AppUserId,
            Type = NotificationType.NewReview,
            TitleEn = "New review", TitleAr = "تقييم جديد",
            BodyEn = $"You received a {request.Rating}-star review.", BodyAr = $"تلقيت تقييم {request.Rating} نجوم.",
            RelatedBookingId = booking.Id
        });
        await _db.SaveChangesAsync(ct);

        return Ok(new ReviewDto(review.Id, review.BookingId, review.ProviderId, customer.FullName, review.Rating, review.Comment, review.ProviderReply, review.CreatedAtUtc));
    }

    [HttpPost("{id:int}/reply")]
    [Authorize(Roles = "Provider")]
    public async Task<ActionResult<ReviewDto>> Reply(int id, [FromBody] ReplyReviewRequest request, CancellationToken ct)
    {
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.AppUserId == User.GetUserId(), ct);
        if (provider is null) return NotFound();

        var review = await _db.Reviews.Include(r => r.Customer).FirstOrDefaultAsync(r => r.Id == id && r.ProviderId == provider.Id, ct);
        if (review is null) return NotFound();

        review.ProviderReply = request.Reply;
        await _db.SaveChangesAsync(ct);

        return Ok(new ReviewDto(review.Id, review.BookingId, review.ProviderId, review.Customer.FullName, review.Rating, review.Comment, review.ProviderReply, review.CreatedAtUtc));
    }
}
