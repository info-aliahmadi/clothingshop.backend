using System.ComponentModel.DataAnnotations;

namespace Hydra.Order.Core.Models.Credit
{
    public class RedeemGiftCardToCreditRequest
    {
        [Required]
        [MaxLength(32)]
        public string Code { get; set; } = string.Empty;
    }
}
