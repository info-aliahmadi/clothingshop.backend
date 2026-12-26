using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Data;

namespace Hydra.Ecommerce.Core.Domain;

/// <summary>Immutable ledger row for store credit.</summary>
public class StoreCreditTransaction : BaseEntity<int>
{
    public int StoreCreditAccountId { get; set; }

    public virtual StoreCreditAccount StoreCreditAccount { get; set; } = null!;

    public StoreCreditTransactionType TransactionType { get; set; }

    /// <summary>Always positive; type determines direction of balance change.</summary>
    public decimal Amount { get; set; }

    public decimal AvailableBalanceAfter { get; set; }

    public decimal ReservedBalanceAfter { get; set; }

    /// <summary>Set when funded by gift-card redeem.</summary>
    public int? GiftCardId { get; set; }

    public virtual GiftCard? GiftCard { get; set; }

    /// <summary>Set when funded by direct top-up payment.</summary>
    public int? CreditTopUpId { get; set; }

    public virtual CreditTopUp? CreditTopUp { get; set; }

    /// <summary>Linked order when spending (Reserve / Capture / Release) or return credit.</summary>
    public int? OrderId { get; set; }

    public virtual Order? Order { get; set; }

    /// <summary>Set when funded by an approved order return.</summary>
    public int? OrderReturnRequestId { get; set; }

    public virtual OrderReturnRequest? OrderReturnRequest { get; set; }

    /// <summary>Linked withdrawal (WithdrawReserve / Capture / Release).</summary>
    public int? CreditWithdrawalRequestId { get; set; }

    public virtual CreditWithdrawalRequest? CreditWithdrawalRequest { get; set; }

    public string? Reference { get; set; }

    public DateTime CreatedOnUtc { get; set; }
}
