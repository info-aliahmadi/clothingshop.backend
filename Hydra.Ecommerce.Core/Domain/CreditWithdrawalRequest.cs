using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Data;

namespace Hydra.Ecommerce.Core.Domain;

/// <summary>
/// Manual cash-out request from store credit. Amount is Reserved on create,
/// Captured when admin marks Paid, Released on reject.
/// </summary>
public class CreditWithdrawalRequest : BaseEntity<int>
{
    public int UserId { get; set; }

    public virtual User User { get; set; } = null!;

    public decimal Amount { get; set; }

    public CreditWithdrawalStatus Status { get; set; }

    public string AccountHolderName { get; set; } = string.Empty;

    public string? BankName { get; set; }

    /// <summary>IBAN or card number for offline payout.</summary>
    public string IbanOrCard { get; set; } = string.Empty;

    public string? CustomerNote { get; set; }

    public string? AdminNote { get; set; }

    public string? PayoutReference { get; set; }

    public DateTime CreatedOnUtc { get; set; }

    public DateTime? ProcessedOnUtc { get; set; }

    public int? ProcessedByUserId { get; set; }

    public virtual User? ProcessedByUser { get; set; }
}
