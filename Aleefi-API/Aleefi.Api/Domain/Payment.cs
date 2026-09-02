using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Aleefi.Api.Domain;

/// <summary>
/// A payment against a single Booking. No raw card data is ever stored — only an opaque
/// <see cref="PaymentMethodToken"/> handed back by the gateway (Moyasar/HyperPay/Tap/PayTabs).
/// </summary>
public class Payment
{
    public int Id { get; set; }

    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    [MaxLength(10)]
    public string Currency { get; set; } = "SAR";

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    /// <summary>Opaque token/reference from the payment gateway — never a raw card number.</summary>
    [MaxLength(250)]
    public string? PaymentMethodToken { get; set; }

    [MaxLength(250)]
    public string? GatewayTransactionId { get; set; }

    [MaxLength(50)]
    public string? GatewayProvider { get; set; }

    public DateTime? AuthorizedAtUtc { get; set; }
    public DateTime? CapturedAtUtc { get; set; }
    public DateTime? RefundedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>A payout of a sitter's earnings for a completed booking to their IBAN.</summary>
public class Payout
{
    public int Id { get; set; }

    public int ProviderId { get; set; }
    public Provider Provider { get; set; } = null!;

    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;

    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    [MaxLength(10)]
    public string Currency { get; set; } = "SAR";

    public PayoutStatus Status { get; set; } = PayoutStatus.Pending;

    [MaxLength(34)]
    public string? DestinationIban { get; set; }

    [MaxLength(250)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? AdminNotes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SettledAtUtc { get; set; }
}
