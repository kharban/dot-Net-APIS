using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>A pet belonging to a Customer. A customer can register multiple pets.</summary>
public class Pet
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public PetSpecies Species { get; set; }

    [MaxLength(100)]
    public string? Breed { get; set; }

    public int? AgeYears { get; set; }

    public PetSize Size { get; set; }

    public PetSex Sex { get; set; }

    public bool IsSpayedOrNeutered { get; set; }

    [MaxLength(300)]
    public string? Temperament { get; set; }

    [MaxLength(2000)]
    public string? MedicalNotes { get; set; }

    [MaxLength(250)]
    public string? PhotoUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<BookingPet> BookingPets { get; set; } = new List<BookingPet>();
}
