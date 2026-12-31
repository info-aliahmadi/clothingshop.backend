using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Data;
using Hydra.Kernel.Enums;

namespace Hydra.Ecommerce.Core.Domain;

public class Order : BaseEntity<int>
{
    public int UserId { get; set; }

    public int? ShipmentId { get; set; }

    public int? AddressId { get; set; }

    public string AddressSnapshot { get; set; }

    /// <summary>
    /// Delivery recipient name (may differ from the account owner).
    /// </summary>
    public string? RecipientName { get; set; }

    /// <summary>
    /// Delivery recipient email (may differ from the account owner).
    /// </summary>
    public string? RecipientEmail { get; set; }

    /// <summary>
    /// Delivery recipient phone (may differ from the account owner).
    /// </summary>
    public string? RecipientPhone { get; set; }

    public ShippingMethod? ShippingMethodId { get; set; }

    /// <summary>
    /// When true, <see cref="ShippingAmount"/> is included in <see cref="FinalPrice"/>.
    /// When false, the customer pays that shipping fee on delivery.
    /// </summary>
    public bool PayShippingNow { get; set; } = true;

    public OrderStatus OrderStatusId { get; set; }

    public ShippingStatus ShippingStatusId { get; set; }

    public PaymentStatus PaymentStatusId { get; set; }

    public PaymentMethod PaymentMethodId { get; set; }

    /// <summary>Online processor selected at checkout. Offline methods have no provider.</summary>
    public PaymentProvider? PaymentProviderId { get; set; }

    public CurrencyType UserCurrencyType { get; set; }

    public decimal ShippingTax { get; set; }
    
    public decimal ShippingAmount { get; set; }
    
    public decimal ShippingAmountTax { get; set; }
    
    public decimal TaxAmount { get; set; }
    
    public decimal DiscountAmount { get; set; }
    
    public decimal TotalAmount { get; set; }
    
    public decimal FinalPrice { get; set; }

    /// <summary>
    /// Store credit tender applied to this order (not a discount).
    /// Gateway charge = <see cref="FinalPrice"/> − StoreCreditAmount.
    /// </summary>
    public decimal StoreCreditAmount { get; set; }

    /// <summary>Customer requested gift wrapping for this order.</summary>
    public bool GiftWrap { get; set; }

    /// <summary>
    /// Gift-wrap fee included in <see cref="FinalPrice"/> when charged;
    /// 0 when wrap is free or not requested.
    /// </summary>
    public decimal GiftWrapAmount { get; set; }
    
    public decimal RefundedAmount { get; set; }
    
    public string CustomerIp { get; set; }
    
    /// <summary>
    /// The current (latest / successful) payment of the order. Previous failed attempts are in <see cref="Payments"/>.
    /// </summary>
    public int? PaymentId { get; set; }

    public virtual Payment? Payment { get; set; }
    
    public bool AllowStoringCreditCardNumber { get; set; }

    public bool Deleted { get; set; }

    public DateTime CreatedOnUtc { get; set; }

    public virtual Address Address { get; set; }


    public virtual ICollection<OrderDiscount> OrderDiscounts { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; }

    public virtual ICollection<OrderNote> OrderNotes { get; set; }

    /// <summary>
    /// All payment attempts of the order (including failed / voided ones).
    /// </summary>
    public virtual ICollection<Payment> Payments { get; set; }

    public virtual ICollection<Shipment> Shipments { get; set; }

    public virtual User User { get; set; }

}