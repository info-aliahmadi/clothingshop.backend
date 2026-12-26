namespace Hydra.Order.Core.Models.GiftCard
{
    public class ConfirmGiftCardPurchaseRequest
    {
        public string Authority { get; set; } = string.Empty;
        public string? Status { get; set; }
    }
}
