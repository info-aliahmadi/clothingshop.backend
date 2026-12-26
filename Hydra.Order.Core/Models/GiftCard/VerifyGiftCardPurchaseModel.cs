namespace Hydra.Order.Core.Models.GiftCard
{
    public class VerifyGiftCardPurchaseModel
    {
        public int PurchaseId { get; set; }
        public bool Succeeded { get; set; }
        public GiftCardModel? GiftCard { get; set; }
        public string? PaymentTrackingCode { get; set; }
    }
}
