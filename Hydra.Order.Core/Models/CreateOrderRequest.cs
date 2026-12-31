using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Constants;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Order.Core.Models
{
    public class CreateOrderRequest
    {
        public int? AddressId { get; set; }
        public string? ShippingRevision { get; set; }
        public ShippingMethod? ShippingMethodId { get; set; }
        public bool PayShippingNow { get; set; } = true;

        /// <summary>Omit to use the active gateway. A supplied value must still match at placement.</summary>
        public PaymentMethod? PaymentMethodId { get; set; }

        /// <summary>Online processor selected at checkout. Offline methods have no provider.</summary>
        public PaymentProvider? PaymentProviderId { get; set; }

        [MaxLength(InputLengthLimits.OrderNote)]
        public string? OrderNote { get; set; }

        public int? DiscountId { get; set; }

        public decimal FinalPrice { get; set; }

        /// <summary>
        /// Requested store-credit tender. Server clamps to available balance and order total.
        /// </summary>
        public decimal StoreCreditAmount { get; set; }

        /// <summary>
        /// Request gift wrapping. Checkout applies the configured wrapping fee.
        /// </summary>
        public decimal? ExpectedGiftWrapAmount { get; set; }
        public bool GiftWrap { get; set; }

        [MaxLength(200)]
        public string? RecipientName { get; set; }

        [MaxLength(InputLengthLimits.MessageEmail)]
        public string? RecipientEmail { get; set; }

        [MaxLength(50)]
        public string? RecipientPhone { get; set; }

        public List<CreateOrderItemRequest> Items { get; set; } = new();

        [MaxLength(50)]
        public string CustomerIp { get; set; } = string.Empty;
    }

    public class CreateOrderItemRequest
    {
        public int ProductVariantId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}
