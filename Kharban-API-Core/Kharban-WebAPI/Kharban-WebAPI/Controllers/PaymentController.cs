using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Kharban_WebAPI.CommonClasses;
using Kharban_WebAPI.Helper;
using Kharban_WebAPI.Models;
using Kharban_WebAPI.Models.Payment;
using Kharban_WebAPI.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;

namespace Kharban_WebAPI.Controllers
{
    [Route("api/v1")]
    [ApiController]
    public class PaymentController : BaseController
    {
        private string WebhookUrl => CombineUrl(SiteKey.TapRedirectBaseUrl, "api/v1/" + APIURL.TAP_WEBHOOK);
        private string RedirectUrl => CombineUrl(SiteKey.TapRedirectBaseUrl, "api/v1/" + APIURL.TAP_REDIRECT);

        private static string CombineUrl(string baseUrl, string path)
        {
            if (string.IsNullOrEmpty(baseUrl)) return path;
            return baseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
        }

        [Authorize]
        [HttpPost, Route(APIURL.CREATE_PLATFORM_FEE_CHARGE)]
        public Task<IActionResult> CreatePlatformFeeCharge([FromBody] CreatePaymentRequest model)
            => CreateCharge(model, "PLATFORM_FEE");

        [Authorize]
        [HttpPost, Route(APIURL.CREATE_BOOKING_PAYMENT)]
        public Task<IActionResult> CreateBookingPayment([FromBody] CreatePaymentRequest model)
            => CreateCharge(model, "BOOKING_PAYMENT");

        private async Task<IActionResult> CreateCharge(CreatePaymentRequest model, string defaultType)
        {
            var resp = new Response<PaymentInitResult>();
            try
            {
                if (model == null) model = new CreatePaymentRequest();
                string userId = GetUserId();
                string currency = string.IsNullOrEmpty(model.currency) ? SiteKey.TapCurrency : model.currency;
                decimal amount = model.amount > 0
                    ? model.amount
                    : (defaultType == "PLATFORM_FEE" ? SiteKey.TapDefaultPlatformFee : 0m);

                if (amount <= 0)
                {
                    resp.success = false;
                    resp.status = (int)EnumClass.ResponseState.InvalidRequest;
                    resp.msg = "A valid payment amount is required.";
                    return Ok(resp);
                }

                string txnRef = "kharban_" + Guid.NewGuid().ToString("N");
                string paymentType = string.IsNullOrEmpty(model.paymentType) ? defaultType : model.paymentType;

                var input = new CreateChargeInput
                {
                    Amount = amount,
                    Currency = currency,
                    Description = string.IsNullOrEmpty(model.description)
                        ? (defaultType == "PLATFORM_FEE" ? "Kharban platform fee" : "Kharban booking payment")
                        : model.description,
                    CustomerName = model.customerName,
                    CountryCode = model.countryCode,
                    PhoneNumber = model.phoneNumber,
                    TransactionReference = txnRef,
                    OrderReference = string.IsNullOrEmpty(model.bookingId) ? txnRef : model.bookingId,
                    WebhookUrl = WebhookUrl,
                    RedirectUrl = RedirectUrl,
                    Metadata = new Dictionary<string, string>
                    {
                        { "user_id", userId ?? "" },
                        { "booking_id", model.bookingId ?? "" },
                        { "payment_type", paymentType }
                    }
                };

                var service = new TapPaymentService();
                var charge = await service.CreateChargeAsync(input);

                var saved = new PaymentRepository().SaveTransaction(new PaymentTransaction
                {
                    charge_id = charge.ChargeId,
                    booking_id = model.bookingId,
                    user_id = userId,
                    amount = amount,
                    currency = currency,
                    status = charge.Success ? (charge.Status ?? "INITIATED") : "FAILED",
                    payment_type = paymentType,
                    gateway_reference = charge.GatewayReference,
                    tap_reference = txnRef,
                    redirect_url = charge.RedirectUrl,
                    raw_response = charge.RawResponse
                });

                if (charge.Success)
                {
                    resp.success = true;
                    resp.status = (int)EnumClass.ResponseState.Success;
                    resp.msg = "Payment created. Redirect the customer to complete the payment.";
                    resp.result = new PaymentInitResult
                    {
                        chargeId = charge.ChargeId,
                        redirectUrl = charge.RedirectUrl,
                        status = charge.Status,
                        transactionId = saved.result
                    };
                }
                else
                {
                    resp.success = false;
                    resp.status = (int)EnumClass.ResponseState.ApiCallError;
                    resp.msg = string.IsNullOrEmpty(charge.ErrorMessage) ? "Unable to create payment." : charge.ErrorMessage;
                }
            }
            catch (Exception ex)
            {
                resp.success = false;
                resp.status = (int)EnumClass.ResponseState.ResposityError;
                resp.msg = ex.Message;
                LoggingRepository.SaveException(ex);
            }
            return Ok(resp);
        }

        [Authorize]
        [HttpPost, Route(APIURL.GET_PAYMENT_STATUS)]
        public IActionResult GetPaymentStatus([FromBody] RefundRequest model)
        {
            var resp = new Response<PaymentStatusResult>();
            try
            {
                if (model == null || string.IsNullOrEmpty(model.chargeId))
                {
                    resp.success = false;
                    resp.status = (int)EnumClass.ResponseState.InvalidRequest;
                    resp.msg = "chargeId is required.";
                    return Ok(resp);
                }
                var status = new PaymentRepository().GetByChargeId(model.chargeId, GetUserId());
                resp.result = status;
                resp.success = status != null;
                resp.status = (int)EnumClass.ResponseState.Success;
                resp.msg = status != null ? "Payment status" : "Transaction not found";
            }
            catch (Exception ex)
            {
                resp.success = false;
                resp.status = (int)EnumClass.ResponseState.ResposityError;
                resp.msg = ex.Message;
                LoggingRepository.SaveException(ex);
            }
            return Ok(resp);
        }

        [Authorize]
        [HttpPost, Route(APIURL.REFUND_PLATFORM_FEE)]
        public async Task<IActionResult> RefundCharge([FromBody] RefundRequest model)
        {
            var resp = new Response<string>();
            try
            {
                if (model == null || string.IsNullOrEmpty(model.chargeId))
                {
                    resp.success = false;
                    resp.status = (int)EnumClass.ResponseState.InvalidRequest;
                    resp.msg = "chargeId is required.";
                    return Ok(resp);
                }
                var service = new TapPaymentService();
                var refund = await service.RefundAsync(
                    model.chargeId,
                    model.amount,
                    string.IsNullOrEmpty(model.currency) ? SiteKey.TapCurrency : model.currency,
                    model.reason);

                if (refund.Success)
                {
                    if (!string.IsNullOrEmpty(refund.RawResponse))
                        new PaymentRepository().MarkRefunded(model.chargeId, refund.RawResponse);
                    resp.success = true;
                    resp.status = (int)EnumClass.ResponseState.Success;
                    resp.msg = "Refund initiated.";
                    resp.result = refund.Status;
                }
                else
                {
                    resp.success = false;
                    resp.status = (int)EnumClass.ResponseState.ApiCallError;
                    resp.msg = refund.ErrorMessage;
                }
            }
            catch (Exception ex)
            {
                resp.success = false;
                resp.status = (int)EnumClass.ResponseState.ResposityError;
                resp.msg = ex.Message;
                LoggingRepository.SaveException(ex);
            }
            return Ok(resp);
        }

        // Tap server-to-server webhook. Anonymous, but the payload signature is verified.
        [AllowAnonymous]
        [HttpPost, Route(APIURL.TAP_WEBHOOK)]
        public async Task<IActionResult> TapWebhook()
        {
            try
            {
                string body;
                using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
                    body = await reader.ReadToEndAsync();
                if (string.IsNullOrEmpty(body)) return BadRequest();

                string hash = Request.Headers.ContainsKey("hashstring") ? Request.Headers["hashstring"].ToString() : "";
                var charge = JObject.Parse(body);

                var service = new TapPaymentService();
                if (!service.VerifyWebhookSignature(hash, charge))
                    return Unauthorized();

                new PaymentRepository().UpdateTransactionFromCharge(charge);
                return Ok();
            }
            catch (Exception ex)
            {
                LoggingRepository.SaveException(ex);
                return Ok();
            }
        }

        // Browser redirect target after the hosted payment page. Tap appends ?tap_id=chrg_xxx.
        [AllowAnonymous]
        [HttpGet, Route(APIURL.TAP_REDIRECT)]
        public async Task<IActionResult> TapRedirect([FromQuery] string tap_id)
        {
            string status = "UNKNOWN";
            try
            {
                if (!string.IsNullOrEmpty(tap_id))
                {
                    var service = new TapPaymentService();
                    var charge = await service.RetrieveChargeAsync(tap_id);
                    status = charge.Status ?? status;
                    if (!string.IsNullOrEmpty(charge.RawResponse))
                        new PaymentRepository().UpdateTransactionFromCharge(JObject.Parse(charge.RawResponse));
                }
            }
            catch (Exception ex)
            {
                LoggingRepository.SaveException(ex);
            }
            // Deep-link back into the mobile app so it can poll getPaymentStatus.
            return Redirect("kharban://payment-result?chargeId=" + (tap_id ?? "") + "&status=" + status);
        }
    }
}
