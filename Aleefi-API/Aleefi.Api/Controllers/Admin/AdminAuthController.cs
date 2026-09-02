using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Application.Interfaces;
using Aleefi.Api.Application.Services;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Email + password authentication for back-office admin/staff accounts.</summary>
[ApiController]
[Route("api/v1/admin/auth")]
public class AdminAuthController : ControllerBase
{
    private readonly AleefiDbContext _db;
    private readonly IJwtTokenService _jwt;

    public AdminAuthController(AleefiDbContext db, IJwtTokenService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    [HttpPost("login")]
    public async Task<ActionResult<AdminAuthResult>> Login([FromBody] AdminLoginRequest request, CancellationToken ct)
    {
        var admin = await _db.AdminUsers.FirstOrDefaultAsync(a => a.Email == request.Email && a.IsActive, ct);
        if (admin is null || !PasswordHasher.Verify(request.Password, admin.PasswordHash))
            return Unauthorized(new AdminAuthResult(false, null, null, "Invalid credentials.", null));

        admin.LastLoginAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var issued = _jwt.IssueForAdmin(admin);
        return Ok(new AdminAuthResult(true, issued.Token, issued.ExpiresAtUtc, null, admin.FullName));
    }
}
