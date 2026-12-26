namespace Hydra.Infrastructure.Notification.Models
{
    public class NotificationActivityModel
    {
        public int Id { get; set; }
        public DateTime CreatedOnUtc { get; set; }
        public string Audience { get; set; } = string.Empty;
        public string EventType { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public int? UserId { get; set; }
        public string? UserName { get; set; }
        public int? ActorUserId { get; set; }
        public string? RelatedEntityType { get; set; }
        public int? RelatedEntityId { get; set; }
        public bool EmailSent { get; set; }
        public bool SmsSent { get; set; }
    }
}
