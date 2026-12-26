using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Data;

namespace Hydra.Ecommerce.Core.Domain;

/// <summary>
/// Customer return request for one or more order lines.
/// On approve, refund amount is credited to the user's store-credit wallet.
/// </summary>
public class OrderReturnRequest : BaseEntity<int>
{
    public int OrderId { get; set; }

    public virtual Order Order { get; set; } = null!;

    public int UserId { get; set; }

    public virtual User User { get; set; } = null!;

    public OrderReturnStatus Status { get; set; }

    public string Reason { get; set; } = string.Empty;

    public string? CustomerNote { get; set; }

    public string? AdminNote { get; set; }

    /// <summary>Server-computed max refund at create time.</summary>
    public decimal RequestedAmount { get; set; }

    /// <summary>Amount actually credited on approve (≤ RequestedAmount).</summary>
    public decimal ApprovedAmount { get; set; }

    public DateTime CreatedOnUtc { get; set; }

    public DateTime? ProcessedOnUtc { get; set; }

    public int? ProcessedByUserId { get; set; }

    public virtual User? ProcessedByUser { get; set; }

    public virtual ICollection<OrderReturnItem> Items { get; set; } = new List<OrderReturnItem>();
}
