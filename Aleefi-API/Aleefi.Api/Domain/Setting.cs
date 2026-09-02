using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>
/// Platform-wide key/value settings (commission %, VAT %, etc.), admin-editable.
/// Read via <c>SettingController</c> (public-safe subset) and <c>AdminSettingController</c> (full CRUD).
/// </summary>
public class Setting
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Value { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    /// <summary>Whether non-admin clients may read this setting via the public SettingController.</summary>
    public bool IsPublic { get; set; } = true;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    // Well-known keys used by PricingService.
    public const string PlatformCommissionPercent = "PlatformCommissionPercent";
    public const string VatPercent = "VatPercent";
}
