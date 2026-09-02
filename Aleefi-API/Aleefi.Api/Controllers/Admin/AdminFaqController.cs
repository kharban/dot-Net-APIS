using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Admin CRUD for bilingual FAQ entries.</summary>
[ApiController]
[Route("api/v1/admin/faqs")]
[Authorize(Roles = "Admin")]
public class AdminFaqController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public AdminFaqController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<FaqDto>>> GetAll(CancellationToken ct)
    {
        var items = await _db.Faqs.OrderBy(f => f.SortOrder)
            .Select(f => new FaqDto(f.Id, f.QuestionEn, f.QuestionAr, f.AnswerEn, f.AnswerAr, f.Audience, f.SortOrder))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<FaqDto>> Create([FromBody] UpsertFaqRequest request, CancellationToken ct)
    {
        var faq = new Faq
        {
            QuestionEn = request.QuestionEn, QuestionAr = request.QuestionAr,
            AnswerEn = request.AnswerEn, AnswerAr = request.AnswerAr,
            Audience = request.Audience, SortOrder = request.SortOrder, IsActive = request.IsActive
        };
        _db.Faqs.Add(faq);
        await _db.SaveChangesAsync(ct);
        return Ok(new FaqDto(faq.Id, faq.QuestionEn, faq.QuestionAr, faq.AnswerEn, faq.AnswerAr, faq.Audience, faq.SortOrder));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<FaqDto>> Update(int id, [FromBody] UpsertFaqRequest request, CancellationToken ct)
    {
        var faq = await _db.Faqs.FirstOrDefaultAsync(f => f.Id == id, ct);
        if (faq is null) return NotFound();

        faq.QuestionEn = request.QuestionEn; faq.QuestionAr = request.QuestionAr;
        faq.AnswerEn = request.AnswerEn; faq.AnswerAr = request.AnswerAr;
        faq.Audience = request.Audience; faq.SortOrder = request.SortOrder; faq.IsActive = request.IsActive;

        await _db.SaveChangesAsync(ct);
        return Ok(new FaqDto(faq.Id, faq.QuestionEn, faq.QuestionAr, faq.AnswerEn, faq.AnswerAr, faq.Audience, faq.SortOrder));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var faq = await _db.Faqs.FirstOrDefaultAsync(f => f.Id == id, ct);
        if (faq is null) return NotFound();
        faq.IsActive = false;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
