using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Data;
using Hydra.Kernel.Enums;

namespace Hydra.Ecommerce.Core.Domain;

/// <summary>
/// Standalone gift-card purchase intent. Gateway details live on <see cref="Payment"/>.
/// </summary>
public class GiftCardPurchase : BaseEntity<int>
{
    public int UserId { get; set; }

    public virtual User User { get; set; } = null!;

    public decimal Amount { get; set; }

    public CurrencyType CurrencyType { get; set; }

    /// <summary>Denormalized from linked Payment for list/filter convenience.</summary>
    public PaymentStatus PaymentStatusId { get; set; }

    public int? PaymentId { get; set; }

    public virtual Payment? Payment { get; set; }

    public DateTime? PaymentDateUtc { get; set; }

    public string? RecipientEmail { get; set; }

    public string? RecipientMessage { get; set; }

    public int? IssuedGiftCardId { get; set; }

    public virtual GiftCard? IssuedGiftCard { get; set; }

    public string CustomerIp { get; set; } = string.Empty;

    public DateTime CreatedOnUtc { get; set; }
}
