using System.Collections.Generic;

namespace Kharban_WebAPI.Models.Payment
{
    /// <summary>Input to TapPaymentService.CreateChargeAsync.</summary>
    public class CreateChargeInput
    {
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public string Description { get; set; }
        public string CustomerName { get; set; }
        public string CountryCode { get; set; }
        public string PhoneNumber { get; set; }
        public string TransactionReference { get; set; }
        public string OrderReference { get; set; }
        public string WebhookUrl { get; set; }
        public string RedirectUrl { get; set; }
        public Dictionary<string, string> Metadata { get; set; }
    }

    /// <summary>Normalised result of a Tap charge / refund / retrieve call.</summary>
    public class TapChargeResult
    {
        public bool Success { get; set; }
        public string ChargeId { get; set; }
        public string Status { get; set; }
        public string RedirectUrl { get; set; }
        public string GatewayReference { get; set; }
        public string ErrorMessage { get; set; }
        public string RawResponse { get; set; }
    }
}
