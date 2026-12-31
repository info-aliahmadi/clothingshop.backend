using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models
{
    public class OrderModel
    {
        public OrderModel()
        {
            OrderNotes = new List<string>();
            VisibleOrderNotes = new List<OrderNoteModel>();
            Items = new List<OrderItemModel>();
        }

        public OrderModel(Ecommerce.Core.Domain.Order order)
        {
            Id = order.Id;
            UserId = order.UserId;

            ShipmentId = order.ShipmentId;
            AddressId = order.AddressId;
            AddressSnapshot = order.AddressSnapshot;
            RecipientName = order.RecipientName;
            RecipientEmail = order.RecipientEmail;
            RecipientPhone = order.RecipientPhone;

            ShippingMethodId = order.ShippingMethodId;
            PayShippingNow = order.PayShippingNow;
            OrderStatusId = order.OrderStatusId;
            ShippingStatusId = order.ShippingStatusId;
            PaymentStatusId = order.PaymentStatusId;
            PaymentMethodId = order.PaymentMethodId;
            PaymentProviderId = order.PaymentProviderId;

            UserCurrencyType = order.UserCurrencyType;

            FinalPrice = order.FinalPrice;
            StoreCreditAmount = order.StoreCreditAmount;
            GiftWrap = order.GiftWrap;
            GiftWrapAmount = order.GiftWrapAmount;
            RefundedAmount = order.RefundedAmount;

            CustomerIp = order.CustomerIp;
            AllowStoringCreditCardNumber = order.AllowStoringCreditCardNumber;

            Deleted = order.Deleted;

            CreatedOnUtc = order.CreatedOnUtc;

            ShippingTax = order.ShippingTax;
            ShippingAmount = order.ShippingAmount;
            ShippingAmountTax = order.ShippingAmountTax;

            TaxAmount = order.TaxAmount;
            DiscountAmount = order.DiscountAmount;
            TotalAmount = order.TotalAmount;

        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public int Id { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public int UserId { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string UserName { get; set; }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string? UserEmail { get; set; }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string UserAvatar { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public int? ShipmentId { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public int? AddressId { get; set; }

        /// <summary>
        /// Structured shipping address captured for this order.
        /// </summary>
        public OrderAddressModel? Address { get; set; }

        /// <summary>
        ///
        /// </summary>
        public string AddressSnapshot { get; set; }

        /// <summary>
        /// Customer delivery note entered at checkout (first customer-visible order note).
        /// </summary>
        public string? DeliveryNote { get; set; }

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

        /// <summary>
        ///
        /// </summary>
        /// <returns></returns>
        public ShippingMethod? ShippingMethodId { get; set; }

        /// <summary>
        /// When true, shipping is included in the amount paid online.
        /// When false, shipping is collected on delivery.
        /// </summary>
        public bool PayShippingNow { get; set; } = true;

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public OrderStatus OrderStatusId { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public ShippingStatus ShippingStatusId { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public PaymentStatus PaymentStatusId { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public PaymentMethod PaymentMethodId { get; set; }

        /// <summary>Online processor selected at checkout. Offline methods have no provider.</summary>
        public PaymentProvider? PaymentProviderId { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public CurrencyType UserCurrencyType { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public decimal FinalPrice { get; set; }

        /// <summary>Store credit tender applied (gateway charge = FinalPrice − this).</summary>
        public decimal StoreCreditAmount { get; set; }

        /// <summary>Customer requested gift wrapping.</summary>
        public bool GiftWrap { get; set; }

        /// <summary>Gift-wrap fee included in FinalPrice (0 when free or not requested).</summary>
        public decimal GiftWrapAmount { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public decimal RefundedAmount { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string CustomerIp { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public bool AllowStoringCreditCardNumber { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public bool Deleted { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public DateTime CreatedOnUtc { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public DateTime? PaymentDateUtc { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public List<string> OrderNotes { get; set; }

        /// <summary>
        /// Notes marked DisplayToCustomer (with timestamps) for the customer order detail UI.
        /// </summary>
        public List<OrderNoteModel> VisibleOrderNotes { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public decimal ShippingTax { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public decimal ShippingAmount { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public decimal ShippingAmountTax { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public decimal TaxAmount { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public decimal DiscountAmount { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public decimal TotalAmount { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public string? TransactionTrackingCode { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public string? PaymentTrackingCode { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public List<OrderItemModel> Items { get; set; }

        public string TrackingNumber { get; set; }
    }
}
