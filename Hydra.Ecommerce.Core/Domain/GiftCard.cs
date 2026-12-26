using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Data;
using Hydra.Kernel.Enums;

namespace Hydra.Ecommerce.Core.Domain;

/// <summary>
/// Issued gift-card code. Created only after a successful <see cref="GiftCardPurchase"/> payment.
/// Redeemed into store credit (never applied directly to an order).
/// </summary>
public class GiftCard : BaseEntity<int>
{
    /// <summary>Normalized uppercase code (unique).</summary>
    public string Code { get; set; } = string.Empty;

    public decimal InitialValue { get; set; }

    public decimal RemainingValue { get; set; }

    public CurrencyType CurrencyType { get; set; }

    public GiftCardStatus Status { get; set; }

    public int PurchasedByUserId { get; set; }

    public virtual User PurchasedByUser { get; set; } = null!;

    public int? PurchaseId { get; set; }

    public virtual GiftCardPurchase? Purchase { get; set; }

    public string? RecipientEmail { get; set; }

    public string? RecipientMessage { get; set; }

    public int? RedeemedByUserId { get; set; }

    public virtual User? RedeemedByUser { get; set; }

    public DateTime? RedeemedOnUtc { get; set; }

    public DateTime? ExpiresOnUtc { get; set; }

    public DateTime CreatedOnUtc { get; set; }
}
