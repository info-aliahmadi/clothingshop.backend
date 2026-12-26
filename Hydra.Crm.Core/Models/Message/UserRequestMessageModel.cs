using Hydra.Kernel.Constants;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Crm.Core.Models.Message
{
    /// <summary>
    /// Payload for authenticated storefront users sending a support request / ticket.
    /// </summary>
    public record UserRequestMessageModel
    {
        [MaxLength(InputLengthLimits.MessageKnowing)]
        public string? Knowing { get; set; }

        [Required]
        [MaxLength(InputLengthLimits.MessageSubject)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [MaxLength(InputLengthLimits.MessageContent)]
        public string Content { get; set; } = string.Empty;
    }
}
