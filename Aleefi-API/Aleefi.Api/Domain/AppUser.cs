using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>
/// Core account row shared by Customers and Providers. Authentication is phone + OTP
/// based (KSA convention, +966 format). Admins use a separate <see cref="AdminUser"/>
/// table with email/password since they log in through a back-office panel.
/// </summary>
public class AppUser
{
    public int Id { get; set; }

    /// <summary>E.164 formatted Saudi mobile number, e.g. +9665XXXXXXXX.</summary>
    [Required, MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    public bool PhoneVerified { get; set; }

    [MaxLength(100)]
    public string? Email { get; set; }

    public UserRole Role { get; set; }

    /// <summary>Minimum sitter age is 18 per KSA rules; date of birth is captured for both roles.</summary>
    public DateOnly? DateOfBirth { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Set by an admin to block misbehaving accounts.</summary>
    public bool IsBlocked { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAtUtc { get; set; }

    public Customer? Customer { get; set; }
    public Provider? Provider { get; set; }
}
