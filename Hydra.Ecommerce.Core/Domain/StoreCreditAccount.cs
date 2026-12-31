using Hydra.Kernel.Enums;
using Hydra.Auth.Domain;
using Hydra.Kernel.Data;

namespace Hydra.Ecommerce.Core.Domain;

/// <summary>
/// Per-user store credit wallet. Funded via top-up or gift-card redeem;
/// spent on orders via Reserve → Capture / Release.
/// </summary>
public class StoreCreditAccount : BaseEntity<int>
{
    public int UserId { get; set; }

    public virtual User User { get; set; } = null!;

    // A wallet never combines balances from different shop currencies.
    public CurrencyType CurrencyType { get; set; } = CurrencyType.Toman;

    public decimal AvailableBalance { get; set; }

    /// <summary>Held for unpaid orders (after Reserve, before Capture/Release).</summary>
    public decimal ReservedBalance { get; set; }

    public DateTime CreatedOnUtc { get; set; }

    public DateTime UpdatedOnUtc { get; set; }

    public virtual ICollection<StoreCreditTransaction> Transactions { get; set; } = new List<StoreCreditTransaction>();
}
