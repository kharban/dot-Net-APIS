using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>A pet sitter offering one or more services. Requires KYC approval before going live.</summary>
public class Provider
{
    public int Id { get; set; }

    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? ProfilePhotoUrl { get; set; }

    [MaxLength(2000)]
    public string? BioEn { get; set; }

    [MaxLength(2000)]
    public string? BioAr { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    /// <summary>Free-text or radius-based description of the area the sitter serves.</summary>
    [MaxLength(250)]
    public string? ServiceArea { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public double ServiceRadiusKm { get; set; } = 10;

    // --- KYC ---
    /// <summary>Saudi National ID (citizens) or Iqama number (residents).</summary>
    [MaxLength(20)]
    public string? NationalIdOrIqama { get; set; }

    [MaxLength(250)]
    public string? IdDocumentUrl { get; set; }

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.NotSubmitted;

    [MaxLength(500)]
    public string? VerificationRejectionReason { get; set; }

    public DateTime? VerificationReviewedAtUtc { get; set; }

    // --- Approval / online state ---
    /// <summary>Admin must approve after KYC before the sitter is bookable.</summary>
    public bool IsApproved { get; set; }

    public bool IsOnline { get; set; }

    public CancellationPolicy CancellationPolicy { get; set; } = CancellationPolicy.Moderate;

    // --- Payout ---
    [MaxLength(34)]
    public string? PayoutIban { get; set; }

    [MaxLength(100)]
    public string? PayoutBankName { get; set; }

    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public int CompletedBookingsCount { get; set; }

    public ICollection<ProviderHomePhoto> HomePhotos { get; set; } = new List<ProviderHomePhoto>();
    public ICollection<SitterService> Services { get; set; } = new List<SitterService>();
    public ICollection<AvailabilitySlot> AvailabilitySlots { get; set; } = new List<AvailabilitySlot>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}

/// <summary>A photo of the sitter's home, shown to prospective boarding customers.</summary>
public class ProviderHomePhoto
{
    public int Id { get; set; }
    public int ProviderId { get; set; }
    public Provider Provider { get; set; } = null!;

    [Required, MaxLength(250)]
    public string PhotoUrl { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}

/// <summary>A day the sitter has marked themselves available (or blocked) for bookings.</summary>
public class AvailabilitySlot
{
    public int Id { get; set; }
    public int ProviderId { get; set; }
    public Provider Provider { get; set; } = null!;

    public DateOnly Date { get; set; }
    public bool IsAvailable { get; set; } = true;

    [MaxLength(200)]
    public string? Note { get; set; }
}
