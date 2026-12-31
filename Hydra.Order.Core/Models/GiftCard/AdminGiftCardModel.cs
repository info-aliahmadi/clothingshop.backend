using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models.GiftCard
{
    /// <summary>Admin gift-card row / detail (list may use masked code).</summary>
    public class AdminGiftCardModel
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public bool CodeIsMasked { get; set; }
        public decimal InitialValue { get; set; }
        public decimal RemainingValue { get; set; }
        public CurrencyType CurrencyType { get; set; }
        public GiftCardStatus Status { get; set; }

        public int PurchasedByUserId { get; set; }
        public string? PurchasedByUserName { get; set; }
        public string? PurchasedByUserEmail { get; set; }
        public string? PurchasedByUserAvatar { get; set; }

        public int? PurchaseId { get; set; }
        // Read the historical route from the linked payment, independent of current settings.
        public PaymentMethod? PaymentMethodId { get; set; }
        public PaymentProvider? PaymentProviderId { get; set; }
        public PaymentStatus? PurchasePaymentStatusId { get; set; }
        public string? PaymentTrackingCode { get; set; }
        public string? TransactionTrackingCode { get; set; }
        public DateTime? PaymentDateUtc { get; set; }

        public string? RecipientEmail { get; set; }
        public string? RecipientMessage { get; set; }

        public int? RedeemedByUserId { get; set; }
        public string? RedeemedByUserName { get; set; }
        public string? RedeemedByUserEmail { get; set; }
        public string? RedeemedByUserAvatar { get; set; }
        public DateTime? RedeemedOnUtc { get; set; }

        public DateTime? ExpiresOnUtc { get; set; }
        public DateTime CreatedOnUtc { get; set; }
    }
}
