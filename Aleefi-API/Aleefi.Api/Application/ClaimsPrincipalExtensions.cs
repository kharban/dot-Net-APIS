using System.Security.Claims;

namespace Aleefi.Api.Application;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The AppUser.Id (or AdminUser.Id for admin tokens) embedded in the JWT's sub/NameIdentifier claim.</summary>
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var id) ? id : throw new InvalidOperationException("No user id claim present.");
    }
}
