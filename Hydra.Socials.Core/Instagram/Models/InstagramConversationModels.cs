namespace Hydra.Socials.Core.Instagram.Models
{
    public class InstagramConversationModel
    {
        public int Id { get; set; }
        public string ParticipantIgSid { get; set; } = string.Empty;
        public string? ParticipantUsername { get; set; }
        public string? ParticipantName { get; set; }
        public string? ParticipantProfilePictureUrl { get; set; }
        public string? LastMessagePreview { get; set; }
        public DateTime? LastMessageAtUtc { get; set; }
        public bool LastMessageFromCustomer { get; set; }
        public int UnreadCount { get; set; }
    }

    public class InstagramMessageModel
    {
        public int Id { get; set; }
        public string? ExternalMessageId { get; set; }
        public string Direction { get; set; } = "inbound";
        public string? Text { get; set; }
        public string? AttachmentType { get; set; }
        public string? AttachmentUrl { get; set; }
        public DateTime SentAtUtc { get; set; }
        public bool IsRead { get; set; }
        public bool IsHumanAgent { get; set; }
        public int? SentByAdminUserId { get; set; }
    }

    public class InstagramConversationDetailModel
    {
        public InstagramConversationModel Conversation { get; set; } = new();
        public List<InstagramMessageModel> Messages { get; set; } = [];
    }

    public class InstagramReplyModel
    {
        public int ConversationId { get; set; }
        public string Text { get; set; } = string.Empty;
        public bool UseHumanAgentTag { get; set; } = true;
    }
}
