using Hydra.Kernel.GeneralModels;

namespace Hydra.Crm.Core.Models.Message
{
    /// <summary>
    /// One customer conversation in the admin support inbox.
    /// </summary>
    public record ConversationModel
    {
        public int UserId { get; set; }

        public AuthorModel? User { get; set; }

        public string? LastMessagePreview { get; set; }

        public DateTime? LastMessageDate { get; set; }

        /// <summary>
        /// inbox = last message from customer; sent = last from staff
        /// </summary>
        public string? LastMessageDirection { get; set; }

        public int UnreadCount { get; set; }
    }
}
