using Aleefi.Api.Application;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>Customer (pet owner) self-service profile.</summary>
[ApiController]
[Route("api/v1/customer")]
[Authorize(Roles = "Customer")]
public class CustomerController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public CustomerController(AleefiDbContext db)
    {
        _db = db;
    }

    public record CustomerProfileDto(int Id, string FullName, string? ProfilePhotoUrl, string? City, string? AddressLine, string PhoneNumber);
    public record UpdateCustomerProfileRequest(string FullName, string? ProfilePhotoUrl, string? City, string? AddressLine, double? Latitude, double? Longitude);

    /// <summary>Gets the signed-in customer's profile.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<CustomerProfileDto>> GetMe(CancellationToken ct)
    {
        var customer = await _db.Customers.Include(c => c.AppUser).FirstOrDefaultAsync(c => c.AppUserId == User.GetUserId(), ct);
        if (customer is null) return NotFound();
        return Ok(new CustomerProfileDto(customer.Id, customer.FullName, customer.ProfilePhotoUrl, customer.City, customer.AddressLine, customer.AppUser.PhoneNumber));
    }

    /// <summary>Updates the signed-in customer's profile.</summary>
    [HttpPut("me")]
    public async Task<ActionResult<CustomerProfileDto>> UpdateMe([FromBody] UpdateCustomerProfileRequest request, CancellationToken ct)
    {
        var customer = await _db.Customers.Include(c => c.AppUser).FirstOrDefaultAsync(c => c.AppUserId == User.GetUserId(), ct);
        if (customer is null) return NotFound();

        customer.FullName = request.FullName;
        customer.ProfilePhotoUrl = request.ProfilePhotoUrl;
        customer.City = request.City;
        customer.AddressLine = request.AddressLine;
        customer.Latitude = request.Latitude;
        customer.Longitude = request.Longitude;
        await _db.SaveChangesAsync(ct);

        return Ok(new CustomerProfileDto(customer.Id, customer.FullName, customer.ProfilePhotoUrl, customer.City, customer.AddressLine, customer.AppUser.PhoneNumber));
    }
}
