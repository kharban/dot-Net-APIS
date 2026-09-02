using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>
/// A one-time-password issued for phone verification, kept in its own table (never on the
/// user row) so codes are short-lived, attempt-limited, and easy to purge/audit independently.
/// </summary>
public class Otp
{
    public int Id { get; set; }

    [Required, MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required, MaxLength(10)]
    public string Code { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public int AttemptCount { get; set; }

    public const int MaxAttempts = 5;

    public bool IsConsumed { get; set; }

    /// <summary>Which role the requester intends to register/login as (Customer or Provider).</summary>
    public UserRole IntendedRole { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
