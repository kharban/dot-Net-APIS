using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Admin management of Customer accounts.</summary>
[ApiController]
[Route("api/v1/admin/customers")]
[Authorize(Roles = "Admin")]
public class AdminCustomerController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public AdminCustomerController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<AdminCustomerListItemDto>>> GetAll([FromQuery] string? search, CancellationToken ct)
    {
        var query = _db.Customers.Include(c => c.AppUser).Include(c => c.Pets).Include(c => c.Bookings).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.FullName.Contains(search) || c.AppUser.PhoneNumber.Contains(search));

        var items = await query
            .Select(c => new AdminCustomerListItemDto(c.Id, c.FullName, c.AppUser.PhoneNumber, c.City, c.AppUser.IsBlocked, c.Pets.Count, c.Bookings.Count, c.AppUser.CreatedAtUtc))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("{id:int}/block")]
    public async Task<IActionResult> Block(int id, [FromBody] BlockUserRequest request, CancellationToken ct)
    {
        var customer = await _db.Customers.Include(c => c.AppUser).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (customer is null) return NotFound();
        customer.AppUser.IsBlocked = request.Block;
        await _db.SaveChangesAsync(ct);
        return Ok(new { customer.AppUser.IsBlocked });
    }
}
