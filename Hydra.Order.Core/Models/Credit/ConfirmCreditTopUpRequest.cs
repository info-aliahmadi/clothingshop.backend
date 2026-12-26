namespace Hydra.Order.Core.Models.Credit
{
    public class ConfirmCreditTopUpRequest
    {
        public string Authority { get; set; } = string.Empty;
        public string? Status { get; set; }
    }
}
