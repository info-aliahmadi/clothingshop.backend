using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models.Credit
{
    public class CreditTopUpModel
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public CurrencyType CurrencyType { get; set; }
        public PaymentStatus PaymentStatusId { get; set; }
        public string? TransactionTrackingCode { get; set; }
        public string? PaymentTrackingCode { get; set; }
        public DateTime? PaymentDateUtc { get; set; }
        public DateTime CreatedOnUtc { get; set; }
    }
}
