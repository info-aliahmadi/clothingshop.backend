using Hydra.Kernel.Constants;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Crm.Core.Models.Subscribe
{
    public class UserSubscribeModel
    {
        [Required]
        [EmailAddress]
        [MaxLength(InputLengthLimits.SubscribeEmail)]
        public string Email { get; set; }

        public int? SubscribeLabelId { get; set; }
    }
}