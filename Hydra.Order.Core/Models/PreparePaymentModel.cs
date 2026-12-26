using Hydra.Ecommerce.Core.Enums;

namespace Hydra.Order.Core.Models
{
    public class PreparePaymentModel
    {
        public int PaymentId { get; set; }

        public PaymentPurpose Purpose { get; set; }

        public int OrderId { get; set; }

        public int? CreditTopUpId { get; set; }

        public int? GiftCardPurchaseId { get; set; }

        public string TransactionTrackingCode { get; set; } = string.Empty;

        public string RedirectUrl { get; set; } = string.Empty;
    }
}
