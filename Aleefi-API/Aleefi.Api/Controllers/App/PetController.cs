using Aleefi.Api.Application;
using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>CRUD for a Customer's pet profiles.</summary>
[ApiController]
[Route("api/v1/pets")]
[Authorize(Roles = "Customer")]
public class PetController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public PetController(AleefiDbContext db)
    {
        _db = db;
    }

    private Task<Customer?> GetCustomerAsync(CancellationToken ct) =>
        _db.Customers.FirstOrDefaultAsync(c => c.AppUserId == User.GetUserId(), ct);

    [HttpGet]
    public async Task<ActionResult<List<PetDto>>> GetAll(CancellationToken ct)
    {
        var customer = await GetCustomerAsync(ct);
        if (customer is null) return NotFound();

        var pets = await _db.Pets.Where(p => p.CustomerId == customer.Id && p.IsActive).ToListAsync(ct);
        return Ok(pets.Select(ToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PetDto>> GetOne(int id, CancellationToken ct)
    {
        var customer = await GetCustomerAsync(ct);
        if (customer is null) return NotFound();
        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.CustomerId == customer.Id, ct);
        if (pet is null) return NotFound();
        return Ok(ToDto(pet));
    }

    [HttpPost]
    public async Task<ActionResult<PetDto>> Create([FromBody] UpsertPetRequest request, CancellationToken ct)
    {
        var customer = await GetCustomerAsync(ct);
        if (customer is null) return NotFound();

        var pet = new Pet
        {
            CustomerId = customer.Id,
            Name = request.Name,
            Species = request.Species,
            Breed = request.Breed,
            AgeYears = request.AgeYears,
            Size = request.Size,
            Sex = request.Sex,
            IsSpayedOrNeutered = request.IsSpayedOrNeutered,
            Temperament = request.Temperament,
            MedicalNotes = request.MedicalNotes,
            PhotoUrl = request.PhotoUrl
        };
        _db.Pets.Add(pet);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetOne), new { id = pet.Id }, ToDto(pet));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PetDto>> Update(int id, [FromBody] UpsertPetRequest request, CancellationToken ct)
    {
        var customer = await GetCustomerAsync(ct);
        if (customer is null) return NotFound();
        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.CustomerId == customer.Id, ct);
        if (pet is null) return NotFound();

        pet.Name = request.Name;
        pet.Species = request.Species;
        pet.Breed = request.Breed;
        pet.AgeYears = request.AgeYears;
        pet.Size = request.Size;
        pet.Sex = request.Sex;
        pet.IsSpayedOrNeutered = request.IsSpayedOrNeutered;
        pet.Temperament = request.Temperament;
        pet.MedicalNotes = request.MedicalNotes;
        pet.PhotoUrl = request.PhotoUrl;

        await _db.SaveChangesAsync(ct);
        return Ok(ToDto(pet));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var customer = await GetCustomerAsync(ct);
        if (customer is null) return NotFound();
        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == id && p.CustomerId == customer.Id, ct);
        if (pet is null) return NotFound();

        pet.IsActive = false; // soft delete: preserves history on past bookings
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static PetDto ToDto(Pet p) => new(p.Id, p.Name, p.Species, p.Breed, p.AgeYears, p.Size, p.Sex, p.IsSpayedOrNeutered, p.Temperament, p.MedicalNotes, p.PhotoUrl, p.IsActive);
}
