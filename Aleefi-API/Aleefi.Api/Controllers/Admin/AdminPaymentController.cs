using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.Admin;

/// <summary>Admin ledger of payments and manual IBAN settlement of sitter payouts.</summary>
[ApiController]
[Route("api/v1/admin/payments")]
[Authorize(Roles = "Admin")]
public class AdminPaymentController : ControllerBase
{
    private readonly AleefiDbContext _db;

    public AdminPaymentController(AleefiDbContext db)
    {
        _db = db;
    }

    [HttpGet("ledger")]
    public async Task<ActionResult<List<PaymentDto>>> GetLedger([FromQuery] PaymentStatus? status, CancellationToken ct)
    {
        var query = _db.Payments.AsQueryable();
        if (status.HasValue) query = query.Where(p => p.Status == status);

        var items = await query.OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new PaymentDto(p.Id, p.BookingId, p.Amount, p.Currency, p.Status, p.PaymentMethodToken, p.GatewayTransactionId, p.CapturedAtUtc))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("payouts")]
    public async Task<ActionResult<List<PayoutDto>>> GetPayouts([FromQuery] PayoutStatus? status, CancellationToken ct)
    {
        var query = _db.Payouts.Include(p => p.Provider).AsQueryable();
        if (status.HasValue) query = query.Where(p => p.Status == status);

        var items = await query.OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new PayoutDto(p.Id, p.ProviderId, p.Provider.FullName, p.BookingId, p.Amount, p.Status, p.DestinationIban, p.Reference, p.CreatedAtUtc, p.SettledAtUtc))
            .ToListAsync(ct);
        return Ok(items);
    }

    /// <summary>Marks a payout as manually settled to the sitter's IBAN (bank transfer reference logged, no live rail integration).</summary>
    [HttpPost("payouts/{id:int}/settle")]
    public async Task<ActionResult<PayoutDto>> SettlePayout(int id, [FromBody] SettlePayoutRequest request, CancellationToken ct)
    {
        var payout = await _db.Payouts.Include(p => p.Provider).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (payout is null) return NotFound();
        if (payout.Status == PayoutStatus.Paid) return BadRequest("Payout already settled.");

        payout.Status = PayoutStatus.Paid;
        payout.Reference = request.Reference;
        payout.AdminNotes = request.AdminNotes;
        payout.SettledAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(new PayoutDto(payout.Id, payout.ProviderId, payout.Provider.FullName, payout.BookingId, payout.Amount, payout.Status, payout.DestinationIban, payout.Reference, payout.CreatedAtUtc, payout.SettledAtUtc));
    }
}
