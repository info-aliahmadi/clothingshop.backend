using System.Text.Json.Serialization;

namespace Hydra.Order.Core.Models.Zarinpal
{
    /// <summary>
    /// POST
    /// https://payment.zarinpal.com/pg/v4/payment/request.json
    /// create paymnet for user to redirect it to payment page
    /// </summary>
    public class ZarinpalCreatePaymentRequest
    {
        public string merchant_id { get; set; }

        public int amount { get; set; }

        /// <summary>
        /// تعیین واحد پولی ریال (IRR) یا تومان(IRT)
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? currency { get; set; }

        public string description { get; set; }

        public string callback_url { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? referrer_id { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ZarinpalCreatePaymentMetadataRequest? metadata { get; set; }
    }

    public class ZarinpalCreatePaymentMetadataRequest
    {
        /// <summary>
        /// Must be in 09xxxxxxxxx format, otherwise ZarinPal returns a validation error.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? mobile { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? email { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? order_id { get; set; }
    }
}
