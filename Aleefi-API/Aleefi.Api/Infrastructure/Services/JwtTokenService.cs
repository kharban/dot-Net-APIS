using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Aleefi.Api.Application.Interfaces;
using Aleefi.Api.Domain;
using Microsoft.IdentityModel.Tokens;

namespace Aleefi.Api.Infrastructure.Services;

public class JwtOptions
{
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "Aleefi";
    public string Audience { get; set; } = "AleefiClients";
    public int ExpiryMinutes { get; set; } = 60 * 24 * 7; // 7 days
}

/// <summary>Issues HMAC-SHA256 signed JWTs. Secret comes from configuration (see appsettings notes).</summary>
public class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(Microsoft.Extensions.Options.IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public JwtIssueResult IssueForAppUser(AppUser user)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.MobilePhone, user.PhoneNumber),
            new(ClaimTypes.Role, user.Role.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        return Issue(claims);
    }

    public JwtIssueResult IssueForAdmin(AdminUser admin)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, admin.Id.ToString()),
            new(ClaimTypes.NameIdentifier, admin.Id.ToString()),
            new(ClaimTypes.Email, admin.Email),
            new(ClaimTypes.Role, UserRole.Admin.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        return Issue(claims);
    }

    private JwtIssueResult Issue(List<Claim> claims)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddMinutes(_options.ExpiryMinutes);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        return new JwtIssueResult(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
