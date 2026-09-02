using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Application.Services;

public record PriceBreakdown(
    decimal BaseRate,
    decimal ExtraPetFeeTotal,
    decimal SubTotal,
    decimal PlatformCommissionRate,
    decimal PlatformCommissionAmount,
    decimal VatRate,
    decimal VatAmount,
    decimal TotalAmount,
    decimal SitterPayoutAmount);

/// <summary>
/// Computes booking prices: rate x duration + extra-pet fee, minus platform commission for the
/// sitter payout, plus 15% Saudi VAT applied to the customer-facing total. All rates are read
/// from <see cref="Setting"/> so admins can tune commission/VAT without a redeploy.
/// </summary>
public class PricingService
{
    private readonly AleefiDbContext _db;

    public PricingService(AleefiDbContext db)
    {
        _db = db;
    }

    public async Task<PriceBreakdown> CalculateAsync(decimal rate, decimal extraPetFee, int extraPetCount, int durationUnits, CancellationToken ct = default)
    {
        var commissionPercent = await GetSettingDecimalAsync(Setting.PlatformCommissionPercent, 15m, ct);
        var vatPercent = await GetSettingDecimalAsync(Setting.VatPercent, 15m, ct);

        var baseTotal = rate * durationUnits;
        var extraPetTotal = extraPetFee * Math.Max(0, extraPetCount) * durationUnits;
        var subTotal = baseTotal + extraPetTotal;

        var commissionRate = commissionPercent / 100m;
        var commissionAmount = Math.Round(subTotal * commissionRate, 2);

        var vatRate = vatPercent / 100m;
        // VAT is charged to the customer on the full service subtotal (KSA rule: 15% on every invoice line).
        var vatAmount = Math.Round(subTotal * vatRate, 2);

        var total = subTotal + vatAmount;
        var sitterPayout = subTotal - commissionAmount;

        return new PriceBreakdown(
            BaseRate: baseTotal,
            ExtraPetFeeTotal: extraPetTotal,
            SubTotal: subTotal,
            PlatformCommissionRate: commissionRate,
            PlatformCommissionAmount: commissionAmount,
            VatRate: vatRate,
            VatAmount: vatAmount,
            TotalAmount: total,
            SitterPayoutAmount: sitterPayout);
    }

    private async Task<decimal> GetSettingDecimalAsync(string key, decimal fallback, CancellationToken ct)
    {
        var setting = await _db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, ct);
        if (setting is null) return fallback;
        return decimal.TryParse(setting.Value, out var value) ? value : fallback;
    }
}
