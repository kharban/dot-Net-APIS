using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Aleefi.Api.Domain;

/// <summary>
/// A booking request from a Customer to a Provider for a given service and date range.
/// Pricing is computed and frozen at Accept time: rate * duration + extra-pet fee,
/// platform commission, and 15% Saudi VAT, all itemized on the record.
/// </summary>
public class Booking
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public int ProviderId { get; set; }
    public Provider Provider { get; set; } = null!;

    public int ServiceCategoryId { get; set; }
    public ServiceCategory ServiceCategory { get; set; } = null!;

    public BookingStatus Status { get; set; } = BookingStatus.Requested;

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    /// <summary>For Drop-In/Dog Walking, an optional time-of-day window on each date.</summary>
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }

    /// <summary>Number of billable nights (overnight) or visits (per-visit) — drives pricing.</summary>
    public int DurationUnits { get; set; } = 1;

    [MaxLength(2000)]
    public string? OwnerNotes { get; set; }

    [MaxLength(500)]
    public string? DeclineReason { get; set; }

    [MaxLength(500)]
    public string? CancellationReason { get; set; }

    // --- Pricing snapshot, SAR (itemized, computed by BookingService/PricingService) ---
    [Column(TypeName = "decimal(10,2)")]
    public decimal BaseRate { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal ExtraPetFeeTotal { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal SubTotal { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal PlatformCommissionRate { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal PlatformCommissionAmount { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal VatRate { get; set; } = 0.15m;

    [Column(TypeName = "decimal(10,2)")]
    public decimal VatAmount { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal TotalAmount { get; set; }

    /// <summary>Amount the sitter is paid out (SubTotal - commission), before VAT which is a platform pass-through.</summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal SitterPayoutAmount { get; set; }

    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAtUtc { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    public ICollection<BookingPet> BookingPets { get; set; } = new List<BookingPet>();
    public ICollection<BookingReportCard> ReportCards { get; set; } = new List<BookingReportCard>();
    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    public Payment? Payment { get; set; }
    public Review? Review { get; set; }
}

/// <summary>Join table: which pet(s) are covered by a booking.</summary>
public class BookingPet
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;
}

/// <summary>
/// A sitter-posted update during an active booking: a daily "report card" (photo + notes)
/// for Boarding/Daycare/House-Sitting, or a GPS-tagged check-in/check-out for Walks/Drop-Ins.
/// </summary>
public class BookingReportCard
{
    public int Id { get; set; }

    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    /// <summary>True for a Dog Walking/Drop-In check-in or check-out event; false for a daily report card.</summary>
    public bool IsCheckEvent { get; set; }

    /// <summary>When IsCheckEvent is true: whether this is the check-in or the check-out of the visit.</summary>
    public bool? IsCheckOut { get; set; }

    [MaxLength(250)]
    public string? PhotoUrl { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
