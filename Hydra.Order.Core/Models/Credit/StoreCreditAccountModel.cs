using Hydra.Kernel.Enums;
namespace Hydra.Order.Core.Models.Credit
{
    public class StoreCreditAccountModel
    {
        public CurrencyType CurrencyType { get; set; }
        public int UserId { get; set; }
        public decimal AvailableBalance { get; set; }
        public decimal ReservedBalance { get; set; }
    }
}
