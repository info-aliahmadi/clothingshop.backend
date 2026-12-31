using Hydra.Ecommerce.Core.Enums;

namespace Hydra.Order.Core.Models
{
    public class PaymentModel
    {

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public int Id { get; set; }


        public int UserId { get; set; }

        public PaymentPurpose Purpose { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public int? OrderId { get; set; }

        public int? CreditTopUpId { get; set; }

        public int? GiftCardPurchaseId { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string TransactionTrackingCode { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string PaymentTrackingCode { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public DateTime? PaymentDateUtc { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public PaymentMethod? PaymentMethodId { get; set; }

        /// <summary>Online processor selected at checkout. Offline methods have no provider.</summary>
        public PaymentProvider? PaymentProviderId { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public PaymentStatus? Status { get; set; }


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
        /// <returns></returns>
        public string CardType { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string CardName { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string CardNumber { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string MaskedCreditCardNumber { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string CardCvv2 { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string CardExpirationMonth { get; set; }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string CardExpirationYear { get; set; }


    }
}