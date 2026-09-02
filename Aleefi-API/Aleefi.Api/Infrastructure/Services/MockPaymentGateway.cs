using Aleefi.Api.Application.Interfaces;

namespace Aleefi.Api.Infrastructure.Services;

/// <summary>
/// Sandbox payment gateway: always returns success with a fabricated transaction id, so the
/// booking → payment → payout flow can be exercised end-to-end with zero external dependency.
///
/// PRODUCTION WIRING: replace with a real KSA gateway integration — Moyasar and HyperPay are
/// the most common for Saudi marketplaces (mada, Apple Pay, Visa/Mastercard support), Tap and
/// PayTabs are solid alternatives. Typical flow: the mobile/web client uses the gateway's SDK
/// to tokenize the card (producing the `paymentMethodToken` this interface receives — the API
/// itself must never see or store the PAN/CVV), then this service calls the gateway's REST API
/// server-side to Authorize/Capture/Refund using API keys from configuration/environment.
/// Register the real implementation in Program.cs:
///   builder.Services.AddScoped&lt;IPaymentGateway, MoyasarPaymentGateway&gt;();
/// </summary>
public class MockPaymentGateway : IPaymentGateway
{
    private readonly ILogger<MockPaymentGateway> _logger;

    public MockPaymentGateway(ILogger<MockPaymentGateway> logger)
    {
        _logger = logger;
    }

    public Task<PaymentAuthorizationResult> AuthorizeAsync(string paymentMethodToken, decimal amount, string currency, string referenceId, CancellationToken ct = default)
    {
        var txnId = $"MOCK-AUTH-{Guid.NewGuid():N}";
        _logger.LogInformation("[MOCK PAYMENT] Authorize {Amount} {Currency} for booking {Reference} -> {TxnId}", amount, currency, referenceId, txnId);
        return Task.FromResult(new PaymentAuthorizationResult(true, txnId, null));
    }

    public Task<PaymentCaptureResult> CaptureAsync(string gatewayTransactionId, decimal amount, CancellationToken ct = default)
    {
        _logger.LogInformation("[MOCK PAYMENT] Capture {Amount} against {TxnId}", amount, gatewayTransactionId);
        return Task.FromResult(new PaymentCaptureResult(true, gatewayTransactionId, null));
    }

    public Task<RefundResult> RefundAsync(string gatewayTransactionId, decimal amount, CancellationToken ct = default)
    {
        _logger.LogInformation("[MOCK PAYMENT] Refund {Amount} against {TxnId}", amount, gatewayTransactionId);
        return Task.FromResult(new RefundResult(true, gatewayTransactionId, null));
    }
}
