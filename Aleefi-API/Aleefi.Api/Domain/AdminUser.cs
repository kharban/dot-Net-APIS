using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>Back-office admin/staff account. Authenticates with email + password (not phone OTP).</summary>
public class AdminUser
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAtUtc { get; set; }
}
