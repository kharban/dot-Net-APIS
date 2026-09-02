using Aleefi.Api.Domain;

namespace Aleefi.Api.Application.DTOs;

public record RequestOtpRequest(string PhoneNumber, UserRole IntendedRole);
public record RequestOtpResponse(bool Sent, DateTime ExpiresAtUtc, string? DevCode);

public record VerifyOtpRequest(string PhoneNumber, string Code, UserRole IntendedRole, string? FullName);
public record AuthResult(bool Success, string? Token, DateTime? ExpiresAtUtc, string? Error, UserProfileDto? Profile);

public record UserProfileDto(int AppUserId, string PhoneNumber, UserRole Role, string FullName, bool IsNewProfile);

public record AdminLoginRequest(string Email, string Password);
public record AdminAuthResult(bool Success, string? Token, DateTime? ExpiresAtUtc, string? Error, string? FullName);
