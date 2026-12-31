using Hydra.Ecommerce.Core.Enums;
using Microsoft.OpenApi.Extensions;

namespace Hydra.Order.Core.Models
{
    public class PaymentViewModel
    {
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public int Id { get; set; }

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
        public string PaymentDateUtcToString => PaymentDateUtc?.ToString("g") ?? string.Empty;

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
        public string PaymentTypeTitle => PaymentMethodId.HasValue ? ((PaymentMethod)PaymentMethodId).GetDisplayName() : string.Empty;

        /// <summary>
        /// 
        /// </summary>
        public string CardName { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public string CardNumber { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public PaymentStatus? Status { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public string StatusTitle => Status.HasValue && Status != 0 ? ((PaymentStatus)Status).GetDisplayName() : string.Empty;
    }
}