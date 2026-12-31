using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Order.Core.Models.GiftCard
{
    public class PurchaseGiftCardRequest
    {
        // Older clients submitted toman amounts without an explicit currency.
        public CurrencyType CurrencyType { get; set; } = CurrencyType.Toman;
        public PaymentProvider? PaymentProviderId { get; set; }
        public decimal Amount { get; set; }

        [EmailAddress]
        [MaxLength(200)]
        public string? RecipientEmail { get; set; }

        [MaxLength(500)]
        public string? RecipientMessage { get; set; }

        [MaxLength(50)]
        public string CustomerIp { get; set; } = string.Empty;
    }
}
