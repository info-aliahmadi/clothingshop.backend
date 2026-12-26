using Hydra.Kernel.Data;

namespace Hydra.Ecommerce.Core.Domain;

public class OrderReturnItem : BaseEntity<int>
{
    public int OrderReturnRequestId { get; set; }

    public virtual OrderReturnRequest OrderReturnRequest { get; set; } = null!;

    public int OrderItemId { get; set; }

    public virtual OrderItem OrderItem { get; set; } = null!;

    public int Quantity { get; set; }

    /// <summary>Per-unit refund contribution before order-level shipping/wrap (after discount share).</summary>
    public decimal UnitRefundAmount { get; set; }
}
