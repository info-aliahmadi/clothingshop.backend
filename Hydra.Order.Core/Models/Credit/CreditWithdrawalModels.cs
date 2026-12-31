using Hydra.Ecommerce.Core.Enums;

namespace Hydra.Order.Core.Models.Credit
{
    public class CreateCreditWithdrawalRequest
    {
        public decimal Amount { get; set; }
        public string AccountHolderName { get; set; } = string.Empty;
        public string? BankName { get; set; }
        public string IbanOrCard { get; set; } = string.Empty;
        public string? CustomerNote { get; set; }
    }

    public class RejectCreditWithdrawalRequest
    {
        public int WithdrawalId { get; set; }
        public string? AdminNote { get; set; }
    }

    public class MarkCreditWithdrawalPaidRequest
    {
        public int WithdrawalId { get; set; }
        public string? PayoutReference { get; set; }
        public string? AdminNote { get; set; }
    }

    public class CreditWithdrawalRequestModel
    {
        // Manual bank withdrawals are restricted to Toman at creation.
        public Hydra.Kernel.Enums.CurrencyType CurrencyType => Hydra.Kernel.Enums.CurrencyType.Toman;
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }
        public string? UserAvatar { get; set; }
        public decimal Amount { get; set; }
        public CreditWithdrawalStatus Status { get; set; }
        public string AccountHolderName { get; set; } = string.Empty;
        public string? BankName { get; set; }
        public string IbanOrCard { get; set; } = string.Empty;
        public string? CustomerNote { get; set; }
        public string? AdminNote { get; set; }
        public string? PayoutReference { get; set; }
        public DateTime CreatedOnUtc { get; set; }
        public DateTime? ProcessedOnUtc { get; set; }
    }

    /// <summary>
    /// Admin helper: gateway cards from Sale.Payment + prior withdrawals.
    /// </summary>
    public class AdminUserPaymentAccountsModel
    {
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }
        public List<AdminUserPaymentAccountModel> Payments { get; set; } = new();
        public List<CreditWithdrawalRequestModel> Withdrawals { get; set; } = new();
    }

    public class AdminUserPaymentAccountModel
    {
        public Hydra.Kernel.Enums.CurrencyType CurrencyType { get; set; }
        public PaymentPurpose Purpose { get; set; }
        public int Id { get; set; }
        public int? OrderId { get; set; }
        public int? CreditTopUpId { get; set; }
        public int? GiftCardPurchaseId { get; set; }
        public decimal Amount { get; set; }
        public PaymentStatus? Status { get; set; }
        public string? MaskedCreditCardNumber { get; set; }
        public string? PaymentTrackingCode { get; set; }
        public DateTime? PaymentDateUtc { get; set; }
        public DateTime CreatedOnUtc { get; set; }
    }
}
