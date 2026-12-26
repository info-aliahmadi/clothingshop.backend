using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models.Credit
{
    public class StoreCreditTransactionModel
    {
        public int Id { get; set; }
        public StoreCreditTransactionType TransactionType { get; set; }
        public decimal Amount { get; set; }
        public decimal AvailableBalanceAfter { get; set; }
        public decimal ReservedBalanceAfter { get; set; }
        public int? GiftCardId { get; set; }
        public int? CreditTopUpId { get; set; }
        public int? OrderId { get; set; }
        public int? OrderReturnRequestId { get; set; }
        public int? CreditWithdrawalRequestId { get; set; }
        public string? Reference { get; set; }
        public DateTime CreatedOnUtc { get; set; }

        // Top-up details
        public PaymentStatus? TopUpPaymentStatusId { get; set; }
        public string? TopUpPaymentTrackingCode { get; set; }
        public string? TopUpTransactionTrackingCode { get; set; }
        public DateTime? TopUpPaymentDateUtc { get; set; }

        // Gift card details
        public string? GiftCardCode { get; set; }
        public decimal? GiftCardInitialValue { get; set; }

        // Order return details
        public OrderReturnStatus? ReturnStatus { get; set; }
        public decimal? ReturnRequestedAmount { get; set; }
        public decimal? ReturnApprovedAmount { get; set; }
        public string? ReturnReason { get; set; }
        public string? ReturnAdminNote { get; set; }

        // Withdrawal details
        public CreditWithdrawalStatus? WithdrawalStatus { get; set; }
        public string? WithdrawalAccountHolderName { get; set; }
        public string? WithdrawalBankName { get; set; }
        public string? WithdrawalIbanOrCard { get; set; }
        public string? WithdrawalAdminNote { get; set; }
        public string? WithdrawalPayoutReference { get; set; }
        public DateTime? WithdrawalProcessedOnUtc { get; set; }
    }
}
