using Aleefi.Api.Application;
using Aleefi.Api.Application.DTOs;
using Aleefi.Api.Application.Interfaces;
using Aleefi.Api.Application.Services;
using Aleefi.Api.Domain;
using Aleefi.Api.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aleefi.Api.Controllers.App;

/// <summary>
/// Captures payment for an accepted booking. Uses <see cref="IPaymentGateway"/> (a sandbox mock
/// by default — see Infrastructure/Services/MockPaymentGateway.cs for real KSA gateway wiring).
/// Only ever receives an opaque payment_method_token, never raw card data.
/// </summary>
[ApiController]
[Route("api/v1/payments")]
[Authorize(Roles = "Customer")]
public class PaymentController : ControllerBase
{
    private readonly AleefiDbContext _db;
    private readonly IPaymentGateway _gateway;
    private readonly BookingService _bookings;

    public PaymentController(AleefiDbContext db, IPaymentGateway gateway, BookingService bookings)
    {
        _db = db;
        _gateway = gateway;
        _bookings = bookings;
    }

    /// <summary>Authorizes and captures payment for an accepted booking, then confirms it.</summary>
    [HttpPost("bookings/{bookingId:int}/capture")]
    public async Task<ActionResult<PaymentDto>> Capture(int bookingId, [FromBody] CaptureMockPaymentRequest request, CancellationToken ct)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.AppUserId == User.GetUserId(), ct);
        if (customer is null) return NotFound();

        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customer.Id, ct);
        if (booking is null) return NotFound();
        if (booking.Status != BookingStatus.Accepted) return BadRequest("Booking must be accepted before payment.");

        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.BookingId == bookingId, ct);
        if (payment is null) return BadRequest("No payment record found for this booking.");

        var auth = await _gateway.AuthorizeAsync(request.PaymentMethodToken, booking.TotalAmount, payment.Currency, bookingId.ToString(), ct);
        if (!auth.Success) return BadRequest(auth.FailureReason ?? "Payment authorization failed.");

        payment.PaymentMethodToken = request.PaymentMethodToken;
        payment.GatewayTransactionId = auth.GatewayTransactionId;
        payment.GatewayProvider = "mock";
        payment.Status = PaymentStatus.Authorized;
        payment.AuthorizedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var capture = await _gateway.CaptureAsync(auth.GatewayTransactionId!, booking.TotalAmount, ct);
        if (!capture.Success) return BadRequest(capture.FailureReason ?? "Payment capture failed.");

        payment.Status = PaymentStatus.Captured;
        payment.CapturedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var confirmResult = await _bookings.ConfirmAfterPaymentAsync(bookingId, ct);
        if (!confirmResult.Success) return BadRequest(confirmResult.Error);

        return Ok(new PaymentDto(payment.Id, payment.BookingId, payment.Amount, payment.Currency, payment.Status, payment.PaymentMethodToken, payment.GatewayTransactionId, payment.CapturedAtUtc));
    }

    [HttpGet("bookings/{bookingId:int}")]
    public async Task<ActionResult<PaymentDto>> GetForBooking(int bookingId, CancellationToken ct)
    {
        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.BookingId == bookingId, ct);
        if (payment is null) return NotFound();
        return Ok(new PaymentDto(payment.Id, payment.BookingId, payment.Amount, payment.Currency, payment.Status, payment.PaymentMethodToken, payment.GatewayTransactionId, payment.CapturedAtUtc));
    }
}
