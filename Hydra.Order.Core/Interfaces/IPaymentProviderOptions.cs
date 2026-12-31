using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Interfaces;

/// <summary>Local availability checks for one processor, without exposing its credentials.</summary>
public interface IPaymentProviderOptions
{
    PaymentProvider Provider { get; }
    bool Configured { get; }
    bool Supports(CurrencyType currency);
}
