using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Admin CRUD for platform settings (commission %, VAT %, etc).</summary>
[ApiController]
[Route("api/v1/admin/settings")]
[Authorize(Roles = "Admin")]
public class AdminSettingController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public AdminSettingController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<UpsertSettingRequest>>> GetAll(CancellationToken ct)
    {
        var items = await _db.Settings
            .Select(s => new UpsertSettingRequest(s.Key, s.Value, s.Description, s.IsPublic))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPut("{key}")]
    public async Task<ActionResult<UpsertSettingRequest>> Upsert(string key, [FromBody] UpsertSettingRequest request, CancellationToken ct)
    {
        var setting = await _db.Settings.FirstOrDefaultAsync(s => s.Key == key, ct);
        if (setting is null)
        {
            setting = new Setting { Key = key };
            _db.Settings.Add(setting);
        }

        setting.Value = request.Value;
        setting.Description = request.Description;
        setting.IsPublic = request.IsPublic;
        setting.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(new UpsertSettingRequest(setting.Key, setting.Value, setting.Description, setting.IsPublic));
    }
}
