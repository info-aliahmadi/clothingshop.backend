using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models.Credit
{
    /// <summary>Admin credit top-up row / detail.</summary>
    public class AdminCreditTopUpModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }
        public decimal Amount { get; set; }
        public CurrencyType CurrencyType { get; set; }
        // Read the historical route from the linked payment, independent of current settings.
        public PaymentMethod? PaymentMethodId { get; set; }
        public PaymentProvider? PaymentProviderId { get; set; }
        public PaymentStatus PaymentStatusId { get; set; }
        public string? TransactionTrackingCode { get; set; }
        public string? PaymentTrackingCode { get; set; }
        public DateTime? PaymentDateUtc { get; set; }
        public string? CustomerIp { get; set; }
        public DateTime CreatedOnUtc { get; set; }
    }
}
