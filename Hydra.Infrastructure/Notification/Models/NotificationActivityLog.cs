namespace Hydra.Infrastructure.Notification.Models
{
    public class NotificationActivityLog
    {
        public const string AudienceCustomer = "Customer";
        public const string AudienceAdmin = "Admin";

        public string Audience { get; set; } = AudienceCustomer;
        public string EventType { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public int? UserId { get; set; }
        public int? ActorUserId { get; set; }
        public string? RelatedEntityType { get; set; }
        public int? RelatedEntityId { get; set; }
        public bool EmailSent { get; set; }
        public bool SmsSent { get; set; }
    }
}
