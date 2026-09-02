using Aleefi.Api.Domain;

namespace Aleefi.Api.Application.Interfaces;

public record JwtIssueResult(string Token, DateTime ExpiresAtUtc);

/// <summary>Issues signed JWTs for app users (Customer/Provider) and admins.</summary>
public interface IJwtTokenService
{
    JwtIssueResult IssueForAppUser(AppUser user);
    JwtIssueResult IssueForAdmin(AdminUser admin);
}
