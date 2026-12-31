using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;
namespace Hydra.Order.Core.Models.Credit
{
    public class CreateCreditTopUpRequest
    {
        // Older clients submitted toman amounts without an explicit currency.
        public CurrencyType CurrencyType { get; set; } = CurrencyType.Toman;
        public PaymentProvider? PaymentProviderId { get; set; }
        public decimal Amount { get; set; }
        public string CustomerIp { get; set; } = string.Empty;
    }
}
