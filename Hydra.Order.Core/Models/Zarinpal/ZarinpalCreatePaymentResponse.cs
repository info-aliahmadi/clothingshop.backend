using System.Text.Json.Serialization;

namespace Hydra.Order.Core.Models.Zarinpal
{
    /// <summary>
    /// response of :
    /// https://payment.zarinpal.com/pg/v4/payment/request.json
    /// Success: { "data": { ... }, "errors": [] }
    /// Failure: { "data": [], "errors": { "code": -9, "message": "...", "validations": [...] } }
    /// </summary>
    public class ZarinpalCreatePaymentResponse
    {
        [JsonConverter(typeof(ZarinpalObjectOrEmptyArrayConverter<ZarinpalCreatePaymentDataResponse>))]
        public ZarinpalCreatePaymentDataResponse? data { get; set; }

        [JsonConverter(typeof(ZarinpalObjectOrEmptyArrayConverter<ZarinpalErrorResponse>))]
        public ZarinpalErrorResponse? errors { get; set; }

        /// <summary>
        /// redirect the user to this url for make a payment (filled by ZarinpalClientService)
        /// </summary>
        [JsonIgnore]
        public string RedirectUrl { get; set; } = string.Empty;
    }

    public class ZarinpalCreatePaymentDataResponse
    {
        public int code { get; set; }

        public string? message { get; set; }

        public string? authority { get; set; }

        public string? fee_type { get; set; }

        public long fee { get; set; }
    }
}
