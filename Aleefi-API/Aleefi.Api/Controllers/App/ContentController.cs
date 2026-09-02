using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>Public read access to bilingual CMS pages (About/Privacy/Terms) and FAQs.</summary>
[ApiController]
[Route("api/v1/content")]
[AllowAnonymous]
public class ContentController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public ContentController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet("cms/{pageType}")]
    public async Task<ActionResult<CmsContentDto>> GetCms(CmsPageType pageType, CancellationToken ct)
    {
        var content = await _db.CmsContents.FirstOrDefaultAsync(c => c.PageType == pageType, ct);
        if (content is null) return NotFound();
        return Ok(new CmsContentDto(content.PageType, content.TitleEn, content.TitleAr, content.BodyEn, content.BodyAr, content.UpdatedAtUtc));
    }

    [HttpGet("faqs")]
    public async Task<ActionResult<List<FaqDto>>> GetFaqs([FromQuery] UserRole? audience, CancellationToken ct)
    {
        var query = _db.Faqs.Where(f => f.IsActive);
        if (audience.HasValue) query = query.Where(f => f.Audience == null || f.Audience == audience);

        var faqs = await query.OrderBy(f => f.SortOrder)
            .Select(f => new FaqDto(f.Id, f.QuestionEn, f.QuestionAr, f.AnswerEn, f.AnswerAr, f.Audience, f.SortOrder))
            .ToListAsync(ct);
        return Ok(faqs);
    }
}
