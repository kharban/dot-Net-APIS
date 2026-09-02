using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>A chat message within the context of a booking, opened once a booking is accepted.</summary>
public class ChatMessage
{
    public int Id { get; set; }

    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    public UserRole SenderRole { get; set; }
    public int SenderAppUserId { get; set; }

    [MaxLength(4000)]
    public string? Text { get; set; }

    [MaxLength(250)]
    public string? AttachmentUrl { get; set; }

    public bool IsRead { get; set; }

    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
}
