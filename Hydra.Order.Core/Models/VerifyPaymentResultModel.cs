using Hydra.Ecommerce.Core.Enums;

namespace Hydra.Order.Core.Models
{
    public class VerifyPaymentResultModel
    {
        public string PaymentTrackingCode { get; set; } = string.Empty;

        public int PaymentId { get; set; }

        public PaymentPurpose Purpose { get; set; }

        public int? OrderId { get; set; }

        public int? CreditTopUpId { get; set; }

        public int? GiftCardPurchaseId { get; set; }
    }
}
