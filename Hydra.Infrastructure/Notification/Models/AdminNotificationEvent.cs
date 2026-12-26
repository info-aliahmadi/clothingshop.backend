namespace Hydra.Infrastructure.Notification.Models
{
    public enum AdminNotificationEvent
    {
        NewMessage,
        PaidOrder,
        NewCustomer,
        NewEmail,
        /// <summary>Gift card purchase paid (reuses paid-order admin toggles).</summary>
        GiftCardPurchased,
        /// <summary>Wallet credit top-up paid (reuses paid-order admin toggles).</summary>
        CreditTopUpPaid,
        /// <summary>Customer submitted an order return (reuses paid-order admin toggles).</summary>
        OrderReturnRequested,
    }
}
