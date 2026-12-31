using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;
using Hydra.Order.Core.Interfaces;

namespace Hydra.Order.Core.Models.Zarinpal
{
    public class ZarinpalOptions : IPaymentProviderOptions
    {
        public PaymentProvider Provider => PaymentProvider.Zarinpal;
        public bool Supports(CurrencyType currency) => currency is CurrencyType.Toman;

        /// <summary>Local configuration check only. The merchant account is verified by the gateway.</summary>
        public bool Configured => !string.IsNullOrWhiteSpace(MerchantId) &&
            Uri.TryCreate(BaseUrl, UriKind.Absolute, out var api) && api.Scheme == "https" &&
            Uri.TryCreate(CallbackUrl, UriKind.Absolute, out var callback) &&
            (callback.Scheme == "https" || (callback.Scheme == "http" && callback.IsLoopback));

        public string BaseUrl { get; set; } = string.Empty; 
        public string MerchantId { get; set; } = string.Empty;
        public string CallbackUrl { get; set; } = string.Empty;
    }
}
