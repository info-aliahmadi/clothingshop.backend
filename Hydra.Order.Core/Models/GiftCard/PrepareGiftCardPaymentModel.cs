namespace Hydra.Order.Core.Models.GiftCard
{
    public class PrepareGiftCardPaymentModel
    {
        public int PurchaseId { get; set; }
        public string? RedirectUrl { get; set; }
        public decimal Amount { get; set; }
    }
}
