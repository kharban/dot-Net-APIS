using System.Security.Cryptography;
using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Application.Interfaces;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Application.Services;

/// <summary>Phone + OTP authentication for Customers and Providers, and JWT issuance.</summary>
public class AuthService
{
    private readonly AleefiDbContext _db;
    private readonly ISmsSender _sms;
    private readonly IJwtTokenService _jwt;
    private readonly IWebHostEnvironment _env;

    private const int OtpLength = 6;
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(5);

    public AuthService(AleefiDbContext db, ISmsSender sms, IJwtTokenService jwt, IWebHostEnvironment env)
    {
        _db = db;
        _sms = sms;
        _jwt = jwt;
        _env = env;
    }

    public async Task<RequestOtpResponse> RequestOtpAsync(RequestOtpRequest request, CancellationToken ct = default)
    {
        var phone = NormalizePhone(request.PhoneNumber);
        var code = GenerateCode();
        var expires = DateTime.UtcNow.Add(OtpLifetime);

        _db.Otps.Add(new Otp
        {
            PhoneNumber = phone,
            Code = code,
            ExpiresAtUtc = expires,
            IntendedRole = request.IntendedRole
        });
        await _db.SaveChangesAsync(ct);

        await _sms.SendAsync(phone, $"Aleefi verification code: {code}. Valid for 5 minutes.", ct);

        // In Development, echo the code back so the API is demoable without a real SMS provider.
        var devCode = _env.IsDevelopment() ? code : null;
        return new RequestOtpResponse(true, expires, devCode);
    }

    public async Task<AuthResult> VerifyOtpAsync(VerifyOtpRequest request, CancellationToken ct = default)
    {
        var phone = NormalizePhone(request.PhoneNumber);

        var otp = await _db.Otps
            .Where(o => o.PhoneNumber == phone && !o.IsConsumed)
            .OrderByDescending(o => o.Id)
            .FirstOrDefaultAsync(ct);

        if (otp is null)
            return new AuthResult(false, null, null, "No pending verification code for this number.", null);

        if (otp.ExpiresAtUtc < DateTime.UtcNow)
            return new AuthResult(false, null, null, "Verification code has expired.", null);

        if (otp.AttemptCount >= Otp.MaxAttempts)
            return new AuthResult(false, null, null, "Too many attempts. Request a new code.", null);

        if (otp.Code != request.Code)
        {
            otp.AttemptCount++;
            await _db.SaveChangesAsync(ct);
            return new AuthResult(false, null, null, "Incorrect code.", null);
        }

        otp.IsConsumed = true;

        var user = await _db.AppUsers
            .Include(u => u.Customer)
            .Include(u => u.Provider)
            .FirstOrDefaultAsync(u => u.PhoneNumber == phone, ct);

        var isNewProfile = false;

        if (user is null)
        {
            user = new AppUser
            {
                PhoneNumber = phone,
                PhoneVerified = true,
                Role = request.IntendedRole
            };
            _db.AppUsers.Add(user);
            isNewProfile = true;
        }
        else
        {
            user.PhoneVerified = true;
            user.LastLoginAtUtc = DateTime.UtcNow;
        }

        if (user.IsBlocked)
        {
            return new AuthResult(false, null, null, "This account has been blocked. Contact support.", null);
        }

        await _db.SaveChangesAsync(ct);

        // Create the role-specific profile row on first verification.
        var fullName = string.IsNullOrWhiteSpace(request.FullName) ? "New User" : request.FullName!.Trim();

        if (request.IntendedRole == UserRole.Customer && user.Customer is null)
        {
            var customer = new Customer { AppUserId = user.Id, FullName = fullName };
            _db.Customers.Add(customer);
            isNewProfile = true;
            await _db.SaveChangesAsync(ct);
        }
        else if (request.IntendedRole == UserRole.Provider && user.Provider is null)
        {
            var provider = new Provider { AppUserId = user.Id, FullName = fullName };
            _db.Providers.Add(provider);
            isNewProfile = true;
            await _db.SaveChangesAsync(ct);
        }

        var displayName = user.Customer?.FullName ?? user.Provider?.FullName ?? fullName;

        var issued = _jwt.IssueForAppUser(user);
        var profile = new UserProfileDto(user.Id, user.PhoneNumber, user.Role, displayName, isNewProfile);
        return new AuthResult(true, issued.Token, issued.ExpiresAtUtc, null, profile);
    }

    private static string GenerateCode()
    {
        Span<byte> bytes = stackalloc byte[4];
        RandomNumberGenerator.Fill(bytes);
        var value = BitConverter.ToUInt32(bytes) % 1_000_000;
        return value.ToString(new string('0', OtpLength));
    }

    /// <summary>Normalizes to KSA E.164 format (+966XXXXXXXXX), accepting local 05XXXXXXXX input too.</summary>
    public static string NormalizePhone(string input)
    {
        var digits = new string(input.Where(char.IsDigit).ToArray());

        if (input.StartsWith("+966")) return "+966" + digits[3..];
        if (digits.StartsWith("966")) return "+" + digits;
        if (digits.StartsWith("0")) return "+966" + digits[1..];
        return "+966" + digits;
    }
}
