using System.Text;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>CSV exports for finance/ops reporting.</summary>
[ApiController]
[Route("api/v1/admin/reports")]
[Authorize(Roles = "Admin")]
public class AdminReportController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public AdminReportController(AleefiDbContext db)
    {
        _db = db;
    }

    /// <summary>Exports all bookings with pricing breakdown as CSV.</summary>
    [HttpGet("bookings.csv")]
    public async Task<IActionResult> ExportBookings([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct)
    {
        var query = _db.Bookings.Include(b => b.Customer).Include(b => b.Provider).Include(b => b.ServiceCategory).AsQueryable();
        if (from.HasValue) query = query.Where(b => b.StartDate >= from);
        if (to.HasValue) query = query.Where(b => b.EndDate <= to);

        var rows = await query.OrderBy(b => b.RequestedAtUtc).ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("BookingId,Customer,Provider,Service,Status,StartDate,EndDate,SubTotal,CommissionAmount,VatAmount,TotalAmount,SitterPayout,RequestedAtUtc");
        foreach (var b in rows)
        {
            sb.AppendLine(string.Join(',',
                b.Id, Csv(b.Customer.FullName), Csv(b.Provider.FullName), Csv(b.ServiceCategory.NameEn), b.Status,
                b.StartDate, b.EndDate, b.SubTotal, b.PlatformCommissionAmount, b.VatAmount, b.TotalAmount, b.SitterPayoutAmount,
                b.RequestedAtUtc.ToString("O")));
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"aleefi-bookings-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    /// <summary>Exports the sitter payout ledger as CSV.</summary>
    [HttpGet("payouts.csv")]
    public async Task<IActionResult> ExportPayouts(CancellationToken ct)
    {
        var rows = await _db.Payouts.Include(p => p.Provider).OrderBy(p => p.CreatedAtUtc).ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("PayoutId,Provider,BookingId,Amount,Status,DestinationIban,Reference,CreatedAtUtc,SettledAtUtc");
        foreach (var p in rows)
        {
            sb.AppendLine(string.Join(',',
                p.Id, Csv(p.Provider.FullName), p.BookingId, p.Amount, p.Status, Csv(p.DestinationIban), Csv(p.Reference),
                p.CreatedAtUtc.ToString("O"), p.SettledAtUtc?.ToString("O")));
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"aleefi-payouts-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private static string Csv(string? value) => value is null ? "" : $"\"{value.Replace("\"", "\"\"")}\"";
}
