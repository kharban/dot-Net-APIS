using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>Public-safe platform settings (e.g. VAT %) that clients need for display purposes.</summary>
[ApiController]
[Route("api/v1/settings")]
[AllowAnonymous]
public class SettingController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public SettingController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<PublicSettingDto>>> GetPublic(CancellationToken ct)
    {
        var settings = await _db.Settings
            .Where(s => s.IsPublic)
            .Select(s => new PublicSettingDto(s.Key, s.Value, s.Description))
            .ToListAsync(ct);
        return Ok(settings);
    }
}
