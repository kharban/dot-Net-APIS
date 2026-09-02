namespace Aleefi.Api.Application.Interfaces;

public record PaymentAuthorizationResult(bool Success, string? GatewayTransactionId, string? FailureReason);
public record PaymentCaptureResult(bool Success, string? GatewayTransactionId, string? FailureReason);
public record RefundResult(bool Success, string? GatewayTransactionId, string? FailureReason);

/// <summary>
/// Abstraction over a KSA payment gateway (Moyasar, HyperPay, Tap, or PayTabs in production).
/// The API never stores raw card data — only the opaque <c>paymentMethodToken</c> the gateway's
/// client-side SDK/checkout hands back after tokenizing the card.
/// </summary>
public interface IPaymentGateway
{
    Task<PaymentAuthorizationResult> AuthorizeAsync(string paymentMethodToken, decimal amount, string currency, string referenceId, CancellationToken ct = default);
    Task<PaymentCaptureResult> CaptureAsync(string gatewayTransactionId, decimal amount, CancellationToken ct = default);
    Task<RefundResult> RefundAsync(string gatewayTransactionId, decimal amount, CancellationToken ct = default);
}
