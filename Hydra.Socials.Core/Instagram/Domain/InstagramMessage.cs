using Hydra.Kernel.Data;

namespace Hydra.Socials.Core.Instagram.Domain
{
    public class InstagramMessage : BaseEntity<int>
    {
        public int ConversationId { get; set; }
        public InstagramConversation Conversation { get; set; } = null!;

        public string? ExternalMessageId { get; set; }
        public InstagramMessageDirection Direction { get; set; }
        public string? Text { get; set; }
        public string? AttachmentType { get; set; }
        public string? AttachmentUrl { get; set; }
        public DateTime SentAtUtc { get; set; }
        public bool IsRead { get; set; }
        public bool IsHumanAgent { get; set; }
        public int? SentByAdminUserId { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public enum InstagramMessageDirection
    {
        Inbound = 0,
        Outbound = 1
    }
}
