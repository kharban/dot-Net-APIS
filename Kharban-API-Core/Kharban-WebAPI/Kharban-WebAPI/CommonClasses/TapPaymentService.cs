using System;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Kharban_WebAPI.Helper;
using Kharban_WebAPI.Models.Payment;
using Kharban_WebAPI.Repository;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kharban_WebAPI.CommonClasses
{
    /// <summary>
    /// Thin client over the Tap Payments v2 API (https://www.tap.company/sa/en/api).
    /// Handles charge creation, retrieval, refunds and webhook signature checks.
    /// </summary>
    public class TapPaymentService
    {
        private static readonly HttpClient httpClient = new HttpClient();

        private string BaseUrl => SiteKey.TapApiBaseUrl;
        private string SecretKey => SiteKey.TapSecretKey;

        public async Task<TapChargeResult> CreateChargeAsync(CreateChargeInput input)
        {
            var result = new TapChargeResult();
            try
            {
                var body = new
                {
                    amount = input.Amount,
                    currency = input.Currency,
                    threeDSecure = true,
                    save_card = false,
                    description = input.Description,
                    metadata = input.Metadata,
                    reference = new { transaction = input.TransactionReference, order = input.OrderReference },
                    receipt = new { email = false, sms = false },
                    customer = new
                    {
                        first_name = string.IsNullOrEmpty(input.CustomerName) ? "Kharban User" : input.CustomerName,
                        phone = new
                        {
                            country_code = string.IsNullOrEmpty(input.CountryCode) ? "966" : input.CountryCode,
                            number = input.PhoneNumber ?? ""
                        }
                    },
                    source = new { id = "src_all" },
                    post = new { url = input.WebhookUrl },
                    redirect = new { url = input.RedirectUrl }
                };

                using (var req = new HttpRequestMessage(HttpMethod.Post, BaseUrl + "charges"))
                {
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SecretKey);
                    req.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
                    var resp = await httpClient.SendAsync(req);
                    var respBody = await resp.Content.ReadAsStringAsync();
                    result.RawResponse = respBody;
                    if (resp.IsSuccessStatusCode)
                    {
                        var jo = JObject.Parse(respBody);
                        result.Success = true;
                        result.ChargeId = (string)jo["id"];
                        result.Status = (string)jo["status"];
                        result.RedirectUrl = (string)jo.SelectToken("transaction.url");
                        result.GatewayReference = (string)jo.SelectToken("reference.gateway");
                    }
                    else
                    {
                        result.Success = false;
                        result.ErrorMessage = respBody;
                    }
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                LoggingRepository.SaveException(ex);
            }
            return result;
        }

        public async Task<TapChargeResult> RetrieveChargeAsync(string chargeId)
        {
            var result = new TapChargeResult();
            try
            {
                using (var req = new HttpRequestMessage(HttpMethod.Get, BaseUrl + "charges/" + chargeId))
                {
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SecretKey);
                    var resp = await httpClient.SendAsync(req);
                    var respBody = await resp.Content.ReadAsStringAsync();
                    result.RawResponse = respBody;
                    if (resp.IsSuccessStatusCode)
                    {
                        var jo = JObject.Parse(respBody);
                        result.Success = true;
                        result.ChargeId = (string)jo["id"];
                        result.Status = (string)jo["status"];
                        result.RedirectUrl = (string)jo.SelectToken("transaction.url");
                        result.GatewayReference = (string)jo.SelectToken("reference.gateway");
                    }
                    else
                    {
                        result.Success = false;
                        result.ErrorMessage = respBody;
                    }
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                LoggingRepository.SaveException(ex);
            }
            return result;
        }

        public async Task<TapChargeResult> RefundAsync(string chargeId, decimal amount, string currency, string reason)
        {
            var result = new TapChargeResult();
            try
            {
                object body = amount > 0
                    ? (object)new { charge_id = chargeId, amount, currency, reason = string.IsNullOrEmpty(reason) ? "requested_by_customer" : reason }
                    : (object)new { charge_id = chargeId, reason = string.IsNullOrEmpty(reason) ? "requested_by_customer" : reason };

                using (var req = new HttpRequestMessage(HttpMethod.Post, BaseUrl + "refunds"))
                {
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SecretKey);
                    req.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
                    var resp = await httpClient.SendAsync(req);
                    var respBody = await resp.Content.ReadAsStringAsync();
                    result.RawResponse = respBody;
                    if (resp.IsSuccessStatusCode)
                    {
                        var jo = JObject.Parse(respBody);
                        result.Success = true;
                        result.ChargeId = (string)jo["id"];
                        result.Status = (string)jo["status"];
                    }
                    else
                    {
                        result.Success = false;
                        result.ErrorMessage = respBody;
                    }
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                LoggingRepository.SaveException(ex);
            }
            return result;
        }

        /// <summary>
        /// Verifies the Tap webhook `hashstring` header against an HMAC-SHA256 of the
        /// charge fields (per Tap's documented ordering), keyed with the secret API key.
        /// </summary>
        public bool VerifyWebhookSignature(string hashHeader, JObject charge)
        {
            try
            {
                if (string.IsNullOrEmpty(hashHeader) || charge == null || string.IsNullOrEmpty(SecretKey))
                    return false;

                string id = (string)charge["id"];
                string currency = (string)charge["currency"];
                decimal amount = charge["amount"] != null ? (decimal)charge["amount"] : 0m;
                string gatewayRef = (string)charge.SelectToken("reference.gateway") ?? "";
                string paymentRef = (string)charge.SelectToken("reference.payment") ?? "";
                string status = (string)charge["status"];
                string created = (string)charge.SelectToken("transaction.created") ?? "";

                string amountStr = amount.ToString("F" + CurrencyDecimals(currency), CultureInfo.InvariantCulture);
                string toHash = "x_id" + id + "x_amount" + amountStr + "x_currency" + currency +
                    "x_gateway_reference" + gatewayRef + "x_payment_reference" + paymentRef +
                    "x_status" + status + "x_created" + created;

                string computed = HmacSha256Hex(toHash, SecretKey);
                return string.Equals(computed, hashHeader, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                LoggingRepository.SaveException(ex);
                return false;
            }
        }

        private static int CurrencyDecimals(string currency)
        {
            if (string.IsNullOrEmpty(currency)) return 2;
            switch (currency.ToUpperInvariant())
            {
                case "KWD":
                case "BHD":
                case "OMR":
                case "TND":
                case "JOD":
                case "LYD":
                    return 3;
                default:
                    return 2;
            }
        }

        private static string HmacSha256Hex(string message, string secret)
        {
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
            {
                var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (var b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
