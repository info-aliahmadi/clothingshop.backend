using Hydra.Kernel.Enums;
namespace Hydra.Order.Core.Models.Credit
{
    public class VerifyCreditTopUpModel
    {
        public int TopUpId { get; set; }
        public bool Succeeded { get; set; }
        public CurrencyType CurrencyType { get; set; }
        public decimal Amount { get; set; }
        public decimal AvailableBalance { get; set; }
        public string? PaymentTrackingCode { get; set; }
    }
}
