namespace Hydra.Order.Core.Models.Credit
{
    public class PrepareCreditTopUpModel
    {
        public int TopUpId { get; set; }
        public string? RedirectUrl { get; set; }
        public decimal Amount { get; set; }
    }
}
