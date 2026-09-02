using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>An in-app / push notification delivered to an AppUser (or broadcast by an admin).</summary>
public class Notification
{
    public int Id { get; set; }

    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;

    public NotificationType Type { get; set; }

    [Required, MaxLength(150)]
    public string TitleEn { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string TitleAr { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? BodyEn { get; set; }

    [MaxLength(1000)]
    public string? BodyAr { get; set; }

    /// <summary>Optional deep-link payload, e.g. bookingId, for the app to route to.</summary>
    public int? RelatedBookingId { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
