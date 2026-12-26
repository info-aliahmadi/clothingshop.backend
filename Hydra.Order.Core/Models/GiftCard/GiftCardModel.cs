using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models.GiftCard
{
    public class GiftCardModel
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public decimal InitialValue { get; set; }
        public decimal RemainingValue { get; set; }
        public CurrencyType CurrencyType { get; set; }
        public GiftCardStatus Status { get; set; }
        public string? RecipientEmail { get; set; }
        public DateTime? ExpiresOnUtc { get; set; }
        public DateTime CreatedOnUtc { get; set; }
    }
}
