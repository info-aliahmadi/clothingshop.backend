using Hydra.Kernel.Constants;
using Hydra.Kernel.GeneralModels;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Product.Core.Models
{
    public class ProductReviewModel
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public AuthorModel User { get; set; }

        public int ProductId { get; set; }

        public bool IsApproved { get; set; }

        [Required]
        [MaxLength(InputLengthLimits.ReviewText)]
        public string ReviewText { get; set; }

        [MaxLength(InputLengthLimits.ReviewReply)]
        public string ReplyText { get; set; }

        public bool CustomerNotifiedOfReply { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        public DateTime CreatedOnUtc { get; set; }
    }
}