using System.Collections.Generic;

namespace Kharban_WebAPI.Models.Payment
{
    /// <summary>Request sent by the mobile apps to start a Tap payment.</summary>
    public class CreatePaymentRequest
    {
        public decimal amount { get; set; }
        public string currency { get; set; }
        public string bookingId { get; set; }
        public string description { get; set; }
        public string customerName { get; set; }
        public string countryCode { get; set; }
        public string phoneNumber { get; set; }
        public string paymentType { get; set; } // PLATFORM_FEE | BOOKING_PAYMENT
    }

    /// <summary>Returned after a charge is created; the app opens redirectUrl.</summary>
    public class PaymentInitResult
    {
        public string chargeId { get; set; }
        public string redirectUrl { get; set; }
        public string status { get; set; }
        public long transactionId { get; set; }
    }

    public class PaymentStatusResult
    {
        public string chargeId { get; set; }
        public string status { get; set; }
        public decimal amount { get; set; }
        public string currency { get; set; }
        public string bookingId { get; set; }
        public string paymentType { get; set; }
    }

    public class RefundRequest
    {
        public string chargeId { get; set; }
        public decimal amount { get; set; }
        public string currency { get; set; }
        public string reason { get; set; }
    }

    /// <summary>Maps to the payment_transaction table.</summary>
    public class PaymentTransaction
    {
        public long id { get; set; }
        public string charge_id { get; set; }
        public string booking_id { get; set; }
        public string user_id { get; set; }
        public decimal amount { get; set; }
        public string currency { get; set; }
        public string status { get; set; }
        public string payment_type { get; set; }
        public string gateway_reference { get; set; }
        public string tap_reference { get; set; }
        public string redirect_url { get; set; }
        public string raw_response { get; set; }
    }
}
