namespace Hydra.Order.Core.Models.Credit
{
    public class CreateCreditTopUpRequest
    {
        public decimal Amount { get; set; }
        public string CustomerIp { get; set; } = string.Empty;
    }
}
