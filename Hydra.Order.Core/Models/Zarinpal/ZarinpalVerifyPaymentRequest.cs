
namespace Hydra.Order.Core.Models.Zarinpal
{
    /// <summary>
    /// POST
    /// https://payment.zarinpal.com/pg/v4/payment/verify.json
    /// verify payment
    /// </summary>
    public class ZarinpalVerifyPaymentRequest
    {
        public string merchant_id { get; set; }

        public int amount { get; set; }

        public string authority { get; set; }

    }

}