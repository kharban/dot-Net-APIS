using System.ComponentModel.DataAnnotations;

namespace Aleefi.Api.Domain;

/// <summary>
/// A bookable service category (Boarding, House Sitting, Drop-In, Dog Walking, Doggy Day Care,
/// plus add-ons Behaviourist Consultation, Grooming, Training). Bilingual name/description.
/// Admin-manageable via <c>AdminCategoryController</c>.
/// </summary>
public class ServiceCategory
{
    public int Id { get; set; }

    public ServiceType Type { get; set; }

    [Required, MaxLength(100)]
    public string NameEn { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string NameAr { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? DescriptionEn { get; set; }

    [MaxLength(1000)]
    public string? DescriptionAr { get; set; }

    [MaxLength(250)]
    public string? IconUrl { get; set; }

    /// <summary>Whether this is a nightly-billed service (Boarding/House Sitting) vs. per-visit/hourly.</summary>
    public bool IsOvernight { get; set; }

    /// <summary>Add-ons (Behaviourist/Grooming/Training) are supplementary, not standalone bookings.</summary>
    public bool IsAddOn { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    public ICollection<SitterService> SitterServices { get; set; } = new List<SitterService>();
}
