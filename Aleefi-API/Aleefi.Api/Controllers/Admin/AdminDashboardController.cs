using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>KPI cards and chart data for the admin dashboard home screen.</summary>
[ApiController]
[Route("api/v1/admin/dashboard")]
[Authorize(Roles = "Admin")]
public class AdminDashboardController : ControllerBase
{
    private readonly AleefiDbContext _db;

    private static readonly BookingStatus[] ActiveStatuses =
    {
        BookingStatus.Accepted, BookingStatus.Confirmed, BookingStatus.InProgress
    };

    public AdminDashboardController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet("kpis")]
    public async Task<ActionResult<DashboardKpiDto>> GetKpis(CancellationToken ct)
    {
        var totalCustomers = await _db.Customers.CountAsync(ct);
        var totalProviders = await _db.Providers.CountAsync(ct);
        var pendingKyc = await _db.Providers.CountAsync(p => p.VerificationStatus == VerificationStatus.Pending, ct);
        var totalBookings = await _db.Bookings.CountAsync(ct);
        var activeBookings = await _db.Bookings.CountAsync(b => ActiveStatuses.Contains(b.Status), ct);
        var completedBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatus.Completed, ct);

        // NOTE: SQLite's EF provider cannot translate Sum(decimal) server-side, so we pull the
        // (small) set of amounts and sum client-side; SQL Server in Production handles it natively.
        var completedAmounts = await _db.Bookings
            .Where(b => b.Status == BookingStatus.Completed)
            .Select(b => new { b.TotalAmount, b.PlatformCommissionAmount })
            .ToListAsync(ct);
        var grossRevenue = completedAmounts.Sum(b => b.TotalAmount);
        var commission = completedAmounts.Sum(b => b.PlatformCommissionAmount);

        var pendingPayoutAmounts = await _db.Payouts.Where(p => p.Status == PayoutStatus.Pending).Select(p => p.Amount).ToListAsync(ct);
        var pendingPayouts = pendingPayoutAmounts.Sum();

        return Ok(new DashboardKpiDto(totalCustomers, totalProviders, pendingKyc, totalBookings, activeBookings, completedBookings, grossRevenue, commission, pendingPayouts));
    }

    [HttpGet("charts")]
    public async Task<ActionResult<DashboardChartsDto>> GetCharts(CancellationToken ct)
    {
        var byStatus = await _db.Bookings
            .GroupBy(b => b.Status)
            .Select(g => new BookingsByStatusPointDto(g.Key.ToString(), g.Count()))
            .ToListAsync(ct);

        var completed = await _db.Bookings
            .Where(b => b.Status == BookingStatus.Completed && b.CompletedAtUtc != null)
            .ToListAsync(ct);

        var byMonth = completed
            .GroupBy(b => new DateTime(b.CompletedAtUtc!.Value.Year, b.CompletedAtUtc!.Value.Month, 1))
            .OrderBy(g => g.Key)
            .Select(g => new RevenueByMonthPointDto(g.Key.ToString("yyyy-MM"), g.Sum(b => b.TotalAmount)))
            .ToList();

        return Ok(new DashboardChartsDto(byStatus, byMonth));
    }
}
