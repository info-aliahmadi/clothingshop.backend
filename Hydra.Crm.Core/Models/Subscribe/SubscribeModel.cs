using Hydra.Kernel.Constants;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Crm.Core.Models.Subscribe
{
    public class SubscribeModel
    {
        public long Id { get; set; }

        public int SubscribeLabelId { get; set; }

        public string SubscribeLabelTitle { get; set; }

        [Required]
        [EmailAddress]
        [MaxLength(InputLengthLimits.SubscribeEmail)]
        public string Email { get; set; }

        public string InsertDate { get; set; }
    }
}