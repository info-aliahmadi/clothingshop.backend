using Hydra.Crm.Core.Domain.Message;
using Hydra.Kernel.Constants;
using Hydra.Kernel.GeneralModels;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Crm.Core.Models.Message
{
    public record MessageModel
    {
        public int Id { get; set; }

        public MessageType MessageType { get; set; }

        /// <summary>Visitor first name on input; combined "name family" after contact handlers.</summary>
        [Required]
        [MaxLength(InputLengthLimits.MessageName)]
        public string Name { get; set; }

        [MaxLength(InputLengthLimits.ContactFamily)]
        public string Family { get; set; }

        [Required]
        [MaxLength(InputLengthLimits.MessageEmail)]
        [EmailAddress]
        public string Email { get; set; }

        public int? FromUserId { get; set; }

        public AuthorModel? FromUser { get; set; }

        [MaxLength(InputLengthLimits.MessageKnowing)]
        public string Knowing { get; set; }

        [Required]
        [MaxLength(InputLengthLimits.MessageSubject)]
        public string Subject { get; set; }

        [Required]
        [MaxLength(InputLengthLimits.MessageContent)]
        public string Content { get; set; }

        public DateTime RegisterDate { get; set; }

        public bool IsDraft { get; set; }

        public bool IsDeleted { get; set; }

        public MessageUserModel ToUser { get; set; }

        public List<MessageUserModel> ToUsers { get; set; }

        public List<int> ToUserIds { get; set; }

        public bool HaveAttachment { get; set; }

        public List<int> Attachments { get; set; } = new();
    }
}
