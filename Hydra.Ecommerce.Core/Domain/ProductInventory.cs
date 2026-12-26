using Hydra.Kernel.Data;

namespace Hydra.Ecommerce.Core.Domain;

public class ProductInventory : BaseEntity<int>
{
    /// <summary>
    /// 
    /// </summary>
    public int VariantId { get; set; }
    /// <summary>
    /// 
    /// </summary>
    public virtual ProductVariant Variant { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public decimal StockQuantity { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public decimal ReservedQuantity { get; set; }

    /// <summary>
    /// تاریخ ساخت
    /// </summary>
    public DateTime CreatedDatetime { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public List<ProductInventoryTransaction> InventoryTransactions { get; set; }

}
