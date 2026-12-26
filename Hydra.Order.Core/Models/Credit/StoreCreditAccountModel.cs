namespace Hydra.Order.Core.Models.Credit
{
    public class StoreCreditAccountModel
    {
        public int UserId { get; set; }
        public decimal AvailableBalance { get; set; }
        public decimal ReservedBalance { get; set; }
    }
}
