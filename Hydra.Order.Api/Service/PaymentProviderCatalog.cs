using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;
using Hydra.Order.Core.Interfaces;

namespace Hydra.Order.Api.Services;

public sealed record PaymentProviderStatus(string Name, bool Configured, bool Compatible, string[] Currencies);

// Use the same request-scoped options in the admin preview and checkout. No provider is a fallback.
public sealed class PaymentProviderCatalog(IEnumerable<IPaymentProviderOptions> providers)
{
    private readonly IPaymentProviderOptions[] entries = providers.ToArray();

    public PaymentProvider? Resolve(string? name, CurrencyType currency) =>
        entries.SingleOrDefault(p => p.Provider.ToString() == name && p.Configured && p.Supports(currency))?.Provider;

    // Expose only the fields required to explain availability, never the options instances.
    public PaymentProviderStatus[] Describe(CurrencyType currency) => entries.Select(p =>
        new PaymentProviderStatus(p.Provider.ToString(), p.Configured, p.Supports(currency),
            CurrencyCodes.Where(pair => p.Supports(pair.Key)).Select(pair => pair.Value).ToArray())).ToArray();

    private static readonly Dictionary<CurrencyType, string> CurrencyCodes = new()
    {
        [CurrencyType.Toman] = "IRT", [CurrencyType.Rial] = "IRR", [CurrencyType.Dinar] = "IQD",
        [CurrencyType.Dollar] = "USD", [CurrencyType.Euro] = "EUR"
    };
}
