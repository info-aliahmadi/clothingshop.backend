using System.ComponentModel.DataAnnotations;

namespace Hydra.Order.Core.Models.GiftCard
{
    public class PurchaseGiftCardRequest
    {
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
