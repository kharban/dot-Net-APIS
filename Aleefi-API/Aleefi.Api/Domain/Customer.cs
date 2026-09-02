using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>A pet owner who books Providers (sitters) for services.</summary>
public class Customer
{
    public int Id { get; set; }

    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? ProfilePhotoUrl { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(250)]
    public string? AddressLine { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
