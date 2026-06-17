using System;
using System.Linq;
using Insight.Database;
using System.Data.SqlClient;
using Kharban_WebAPI.Helper;
using Kharban_WebAPI.Models;
using Kharban_WebAPI.Models.Payment;
using Newtonsoft.Json.Linq;

namespace Kharban_WebAPI.Repository
{
    public class PaymentRepository
    {
        public Response<long> SaveTransaction(PaymentTransaction txn)
        {
            var returnModel = new Response<long>();
            try
            {
                using (SqlConnection DB = new SqlConnection(SiteKey.ConnectionString))
                {
                    long id = DB.QuerySql<long>(@"
INSERT INTO payment_transaction
(charge_id, booking_id, user_id, amount, currency, status, payment_type, gateway_reference, tap_reference, redirect_url, raw_response, created_date, updated_date)
VALUES
(@charge_id, @booking_id, @user_id, @amount, @currency, @status, @payment_type, @gateway_reference, @tap_reference, @redirect_url, @raw_response, GETUTCDATE(), GETUTCDATE());
SELECT CAST(SCOPE_IDENTITY() AS BIGINT);", txn).FirstOrDefault();

                    returnModel.result = id;
                    returnModel.success = true;
                    returnModel.status = (int)EnumClass.ResponseState.Success;
                    returnModel.msg = "Transaction saved";
                }
            }
            catch (Exception ex)
            {
                returnModel.success = false;
                returnModel.status = (int)EnumClass.ResponseState.ResposityError;
                returnModel.msg = ex.Message;
                LoggingRepository.SaveException(ex);
            }
            return returnModel;
        }

        /// <summary>Applies the latest charge state (from webhook or retrieve) to the stored row.</summary>
        public void UpdateTransactionFromCharge(JObject charge)
        {
            try
            {
                if (charge == null) return;
                string chargeId = (string)charge["id"];
                if (string.IsNullOrEmpty(chargeId)) return;
                string status = (string)charge["status"];
                string gatewayRef = (string)charge.SelectToken("reference.gateway") ?? "";

                using (SqlConnection DB = new SqlConnection(SiteKey.ConnectionString))
                {
                    DB.ExecuteSql(@"UPDATE payment_transaction
                        SET status = @status, gateway_reference = @gatewayRef, raw_response = @raw, updated_date = GETUTCDATE()
                        WHERE charge_id = @chargeId",
                        new { status, gatewayRef, raw = charge.ToString(), chargeId });
                }
            }
            catch (Exception ex)
            {
                LoggingRepository.SaveException(ex);
            }
        }

        public void MarkRefunded(string chargeId, string raw)
        {
            try
            {
                using (SqlConnection DB = new SqlConnection(SiteKey.ConnectionString))
                {
                    DB.ExecuteSql(@"UPDATE payment_transaction
                        SET status = 'REFUNDED', raw_response = @raw, updated_date = GETUTCDATE()
                        WHERE charge_id = @chargeId",
                        new { raw, chargeId });
                }
            }
            catch (Exception ex)
            {
                LoggingRepository.SaveException(ex);
            }
        }

        public PaymentStatusResult GetByChargeId(string chargeId, string userId)
        {
            try
            {
                using (SqlConnection DB = new SqlConnection(SiteKey.ConnectionString))
                {
                    return DB.QuerySql<PaymentStatusResult>(
                        @"SELECT charge_id chargeId, status, amount, currency, booking_id bookingId, payment_type paymentType
                          FROM payment_transaction WHERE charge_id = @chargeId",
                        new { chargeId }).FirstOrDefault();
                }
            }
            catch (Exception ex)
            {
                LoggingRepository.SaveException(ex);
                return null;
            }
        }
    }
}
