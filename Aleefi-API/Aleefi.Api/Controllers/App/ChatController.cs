using Aleefi.Api.Application;
using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>Per-booking chat between Customer and Provider, opened once a booking is accepted.</summary>
[ApiController]
[Route("api/v1/bookings/{bookingId:int}/messages")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public ChatController(AleefiDbContext db)
    {
        _db = db;
    }

    private async Task<Booking?> LoadAuthorizedBookingAsync(int bookingId, CancellationToken ct)
    {
        var userId = User.GetUserId();
        var booking = await _db.Bookings.Include(b => b.Customer).Include(b => b.Provider).FirstOrDefaultAsync(b => b.Id == bookingId, ct);
        if (booking is null) return null;

        var isParty = (User.IsInRole("Customer") && booking.Customer.AppUserId == userId)
                      || (User.IsInRole("Provider") && booking.Provider.AppUserId == userId);
        return isParty ? booking : null;
    }

    [HttpGet]
    public async Task<ActionResult<List<ChatMessageDto>>> GetMessages(int bookingId, CancellationToken ct)
    {
        var booking = await LoadAuthorizedBookingAsync(bookingId, ct);
        if (booking is null) return NotFound();

        var messages = await _db.ChatMessages
            .Where(m => m.BookingId == bookingId)
            .OrderBy(m => m.SentAtUtc)
            .Select(m => new ChatMessageDto(m.Id, m.BookingId, m.SenderRole, m.Text, m.AttachmentUrl, m.IsRead, m.SentAtUtc))
            .ToListAsync(ct);
        return Ok(messages);
    }

    [HttpPost]
    public async Task<ActionResult<ChatMessageDto>> Send(int bookingId, [FromBody] SendChatMessageRequest request, CancellationToken ct)
    {
        var booking = await LoadAuthorizedBookingAsync(bookingId, ct);
        if (booking is null) return NotFound();

        if (booking.Status is BookingStatus.Requested or BookingStatus.Declined)
            return BadRequest("Chat opens once the booking is accepted.");

        var role = User.IsInRole("Customer") ? UserRole.Customer : UserRole.Provider;
        var message = new ChatMessage
        {
            BookingId = bookingId,
            SenderRole = role,
            SenderAppUserId = User.GetUserId(),
            Text = request.Text,
            AttachmentUrl = request.AttachmentUrl
        };
        _db.ChatMessages.Add(message);
        await _db.SaveChangesAsync(ct);

        var recipientUserId = role == UserRole.Customer ? booking.Provider.AppUserId : booking.Customer.AppUserId;
        _db.Notifications.Add(new Notification
        {
            AppUserId = recipientUserId,
            Type = NotificationType.NewMessage,
            TitleEn = "New message", TitleAr = "رسالة جديدة",
            BodyEn = request.Text, BodyAr = request.Text,
            RelatedBookingId = bookingId
        });
        await _db.SaveChangesAsync(ct);

        return Ok(new ChatMessageDto(message.Id, message.BookingId, message.SenderRole, message.Text, message.AttachmentUrl, message.IsRead, message.SentAtUtc));
    }
}
