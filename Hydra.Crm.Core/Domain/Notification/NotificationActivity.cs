using Hydra.Kernel.Data;

namespace Hydra.Crm.Core.Domain.Notification
{
    public class NotificationActivity : BaseEntity<int>
    {
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>Customer | Admin</summary>
        public string Audience { get; set; } = "Customer";

        public string EventType { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Message { get; set; } = string.Empty;

        /// <summary>Recipient / subject customer when applicable.</summary>
        public int? UserId { get; set; }

        /// <summary>Who triggered the notification.</summary>
        public int? ActorUserId { get; set; }

        public string? RelatedEntityType { get; set; }

        public int? RelatedEntityId { get; set; }

        public bool EmailSent { get; set; }

        public bool SmsSent { get; set; }
    }
}
