using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>Public read-only catalog of bilingual service categories.</summary>
[ApiController]
[Route("api/v1/categories")]
[AllowAnonymous]
public class CategoryController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public CategoryController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll(CancellationToken ct)
    {
        var categories = await _db.ServiceCategories
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder)
            .Select(c => new CategoryDto(c.Id, c.Type, c.NameEn, c.NameAr, c.DescriptionEn, c.DescriptionAr, c.IconUrl, c.IsOvernight, c.IsAddOn, c.SortOrder))
            .ToListAsync(ct);
        return Ok(categories);
    }
}
