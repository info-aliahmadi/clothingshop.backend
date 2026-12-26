using Hydra.Kernel.Data;

namespace Hydra.Socials.Core.Instagram.Domain
{
    public class InstagramConversation : BaseEntity<int>
    {
        public int ConnectionId { get; set; }
        public InstagramConnection Connection { get; set; } = null!;

        /// <summary>
        /// Instagram-scoped user id (IGSID) of the customer.
        /// </summary>
        public string ParticipantIgSid { get; set; } = string.Empty;
        public string? ParticipantUsername { get; set; }
        public string? ParticipantName { get; set; }
        public string? ParticipantProfilePictureUrl { get; set; }

        public string? LastMessagePreview { get; set; }
        public DateTime? LastMessageAtUtc { get; set; }
        public bool LastMessageFromCustomer { get; set; }
        public int UnreadCount { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }

        public List<InstagramMessage> Messages { get; set; } = [];
    }
}
