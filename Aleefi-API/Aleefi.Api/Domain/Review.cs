using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>A Customer's rating/review of a Provider after a completed Booking.</summary>
public class Review
{
    public int Id { get; set; }

    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public int ProviderId { get; set; }
    public Provider Provider { get; set; } = null!;

    [Range(1, 5)]
    public int Rating { get; set; }

    [MaxLength(2000)]
    public string? Comment { get; set; }

    /// <summary>Sitter's public reply to the review, if any.</summary>
    [MaxLength(2000)]
    public string? ProviderReply { get; set; }

    /// <summary>Set by an admin moderator to hide a review from public listings.</summary>
    public bool IsHidden { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
