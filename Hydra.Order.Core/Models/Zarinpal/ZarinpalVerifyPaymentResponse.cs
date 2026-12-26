using System.Text.Json.Serialization;

namespace Hydra.Order.Core.Models.Zarinpal
{
    /// <summary>
    /// response of :
    /// https://payment.zarinpal.com/pg/v4/payment/verify.json
    /// </summary>
    public class ZarinpalVerifyPaymentResponse
    {
        [JsonConverter(typeof(ZarinpalObjectOrEmptyArrayConverter<ZarinpalVerifyPaymentDataResponse>))]
        public ZarinpalVerifyPaymentDataResponse? data { get; set; }

        [JsonConverter(typeof(ZarinpalObjectOrEmptyArrayConverter<ZarinpalErrorResponse>))]
        public ZarinpalErrorResponse? errors { get; set; }
    }

    public class ZarinpalVerifyPaymentDataResponse
    {
        /// <summary>
        /// 100 = verified now, 101 = already verified before
        /// </summary>
        public int code { get; set; }

        public string? message { get; set; }

        public string? card_hash { get; set; }

        public string? card_pan { get; set; }

        public long ref_id { get; set; }

        public string? fee_type { get; set; }

        public long fee { get; set; }
    }
}
