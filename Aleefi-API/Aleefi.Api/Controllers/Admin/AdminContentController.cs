using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Admin CRUD for bilingual CMS pages (About/Privacy/Terms, customer + sitter variants).</summary>
[ApiController]
[Route("api/v1/admin/content")]
[Authorize(Roles = "Admin")]
public class AdminContentController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public AdminContentController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<CmsContentDto>>> GetAll(CancellationToken ct)
    {
        var items = await _db.CmsContents
            .Select(c => new CmsContentDto(c.PageType, c.TitleEn, c.TitleAr, c.BodyEn, c.BodyAr, c.UpdatedAtUtc))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPut("{pageType}")]
    public async Task<ActionResult<CmsContentDto>> Upsert(CmsPageType pageType, [FromBody] UpsertCmsContentRequest request, CancellationToken ct)
    {
        var content = await _db.CmsContents.FirstOrDefaultAsync(c => c.PageType == pageType, ct);
        if (content is null)
        {
            content = new CmsContent { PageType = pageType };
            _db.CmsContents.Add(content);
        }

        content.TitleEn = request.TitleEn;
        content.TitleAr = request.TitleAr;
        content.BodyEn = request.BodyEn;
        content.BodyAr = request.BodyAr;
        content.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(new CmsContentDto(content.PageType, content.TitleEn, content.TitleAr, content.BodyEn, content.BodyAr, content.UpdatedAtUtc));
    }
}
