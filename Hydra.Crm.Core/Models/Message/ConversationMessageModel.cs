using Hydra.Crm.Core.Domain.Message;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Crm.Core.Models.Message
{
    /// <summary>
    /// A single message in an admin↔customer conversation timeline.
    /// Direction is relative to the staff user (inbox = from customer, sent = from staff).
    /// </summary>
    public record ConversationMessageModel
    {
        public int Id { get; set; }

        public MessageType MessageType { get; set; }

        public string Subject { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public DateTime RegisterDate { get; set; }

        public int? FromUserId { get; set; }

        public AuthorModel? FromUser { get; set; }

        public string Direction { get; set; } = "inbox";

        public bool IsRead { get; set; }

        public bool HaveAttachment { get; set; }

        public List<int> Attachments { get; set; } = new();
    }
}
