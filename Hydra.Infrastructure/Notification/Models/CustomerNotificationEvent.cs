namespace Hydra.Infrastructure.Notification.Models
{
    public enum CustomerNotificationEvent
    {
        Welcome,
        OrderPaid,
        OrderNote,
        OrderShipped,
        PasswordChanged,
        AddressAdded,
        AddressUpdated,
        ReviewAdded,
        ReviewReplied,
        /// <summary>Buyer: gift card payment succeeded and code issued.</summary>
        GiftCardPurchased,
        /// <summary>Optional recipient email when a gift card is purchased for someone else.</summary>
        GiftCardReceived,
        /// <summary>Gift card purchaser: card was redeemed (includes redeemer name).</summary>
        GiftCardRedeemed,
        /// <summary>Customer: wallet credit top-up payment succeeded.</summary>
        CreditTopUpPaid,
        /// <summary>Customer submitted an order return request.</summary>
        OrderReturnRequested,
        /// <summary>Admin approved an order return (credit added).</summary>
        OrderReturnApproved,
        /// <summary>Admin rejected an order return.</summary>
        OrderReturnRejected,
        /// <summary>Logged-in user left items in cart without completing checkout.</summary>
        AbandonedCart,
    }
}
