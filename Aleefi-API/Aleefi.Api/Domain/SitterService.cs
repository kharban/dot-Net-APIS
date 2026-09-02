namespace Aleefi.Api.Domain;

/// <summary>
/// A Provider's offering + pricing for one <see cref="ServiceCategory"/>: the base rate
/// (per night for overnight services, per visit/hour otherwise) plus an extra-pet fee.
/// All amounts are in SAR, VAT-exclusive (VAT is applied at booking time).
/// </summary>
public class SitterService
{
    public int Id { get; set; }

    public int ProviderId { get; set; }
    public Provider Provider { get; set; } = null!;

    public int ServiceCategoryId { get; set; }
    public ServiceCategory ServiceCategory { get; set; } = null!;

    /// <summary>Rate per night (overnight services) or per visit/hour (others), SAR, excl. VAT.</summary>
    public decimal Rate { get; set; }

    /// <summary>Extra flat fee charged per additional pet beyond the first, SAR, excl. VAT.</summary>
    public decimal ExtraPetFee { get; set; }

    public bool IsActive { get; set; } = true;
}
