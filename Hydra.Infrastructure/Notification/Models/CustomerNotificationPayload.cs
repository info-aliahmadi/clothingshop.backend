namespace Hydra.Infrastructure.Notification.Models
{
    public class CustomerNotificationPayload
    {
        public string? ToEmail { get; set; }
        public string? ToPhone { get; set; }
        public string? CustomerName { get; set; }

        /// <summary>Recipient / subject user for activity log.</summary>
        public int? UserId { get; set; }

        /// <summary>Who triggered the notification (for activity log).</summary>
        public int? ActorUserId { get; set; }

        public string? RelatedEntityType { get; set; }
        public int? RelatedEntityId { get; set; }

        /// <summary>Used by OrderPaid, OrderNote, OrderShipped.</summary>
        public int OrderId { get; set; }

        /// <summary>Used by OrderPaid.</summary>
        public decimal FinalPrice { get; set; }

        /// <summary>Used by OrderPaid (email body line items).</summary>
        public IEnumerable<(string ProductName, int Quantity, decimal LineTotal)>? Items { get; set; }

        /// <summary>Used by OrderNote / ReviewReplied.</summary>
        public string? Note { get; set; }

        /// <summary>Used by OrderShipped.</summary>
        public string? TrackingNumber { get; set; }

        /// <summary>Used by ReviewAdded / ReviewReplied.</summary>
        public string? ProductName { get; set; }

        /// <summary>Used by ReviewReplied.</summary>
        public string? ReplyText { get; set; }

        /// <summary>Used by GiftCardPurchased / GiftCardReceived / GiftCardRedeemed.</summary>
        public string? GiftCardCode { get; set; }

        /// <summary>Optional personal message on a purchased gift card.</summary>
        public string? RecipientMessage { get; set; }

        /// <summary>Display name of the user who redeemed the gift card.</summary>
        public string? ActorDisplayName { get; set; }

        /// <summary>Used by AbandonedCart (total quantity of cart lines).</summary>
        public int CartItemCount { get; set; }
    }
}
