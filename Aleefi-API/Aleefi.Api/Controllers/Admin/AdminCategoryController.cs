using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Admin bilingual CRUD for service categories.</summary>
[ApiController]
[Route("api/v1/admin/categories")]
[Authorize(Roles = "Admin")]
public class AdminCategoryController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public AdminCategoryController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll(CancellationToken ct)
    {
        var items = await _db.ServiceCategories.OrderBy(c => c.SortOrder)
            .Select(c => new CategoryDto(c.Id, c.Type, c.NameEn, c.NameAr, c.DescriptionEn, c.DescriptionAr, c.IconUrl, c.IsOvernight, c.IsAddOn, c.SortOrder))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create([FromBody] UpsertCategoryRequest request, CancellationToken ct)
    {
        var category = new ServiceCategory
        {
            Type = request.Type,
            NameEn = request.NameEn,
            NameAr = request.NameAr,
            DescriptionEn = request.DescriptionEn,
            DescriptionAr = request.DescriptionAr,
            IconUrl = request.IconUrl,
            IsOvernight = request.IsOvernight,
            IsAddOn = request.IsAddOn,
            IsActive = request.IsActive,
            SortOrder = request.SortOrder
        };
        _db.ServiceCategories.Add(category);
        await _db.SaveChangesAsync(ct);
        return Ok(new CategoryDto(category.Id, category.Type, category.NameEn, category.NameAr, category.DescriptionEn, category.DescriptionAr, category.IconUrl, category.IsOvernight, category.IsAddOn, category.SortOrder));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CategoryDto>> Update(int id, [FromBody] UpsertCategoryRequest request, CancellationToken ct)
    {
        var category = await _db.ServiceCategories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null) return NotFound();

        category.Type = request.Type;
        category.NameEn = request.NameEn;
        category.NameAr = request.NameAr;
        category.DescriptionEn = request.DescriptionEn;
        category.DescriptionAr = request.DescriptionAr;
        category.IconUrl = request.IconUrl;
        category.IsOvernight = request.IsOvernight;
        category.IsAddOn = request.IsAddOn;
        category.IsActive = request.IsActive;
        category.SortOrder = request.SortOrder;

        await _db.SaveChangesAsync(ct);
        return Ok(new CategoryDto(category.Id, category.Type, category.NameEn, category.NameAr, category.DescriptionEn, category.DescriptionAr, category.IconUrl, category.IsOvernight, category.IsAddOn, category.SortOrder));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var category = await _db.ServiceCategories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null) return NotFound();
        category.IsActive = false;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
