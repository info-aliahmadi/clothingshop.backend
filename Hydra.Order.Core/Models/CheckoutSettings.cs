using Hydra.Kernel;
using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models;

public sealed class CheckoutSettings
{
    // Credentials alone never enable a gateway. The provider must be selected explicitly.
    public string? Method { get; set; } = "Online";
    public string? Provider { get; set; }
    public string Currency { get; set; } = "IRT";
    public bool GiftWrapEnabled { get; set; }
    public decimal? GiftWrapAmount { get; set; }

    public CurrencyType Unit => ShopCurrencies.Unit(Currency);

    public decimal Wrap => GiftWrapAmount ?? 0;

    // Provider credentials and supported currencies belong to the individual gateway options.
    public bool OnlineEnabled => Method == "Online" && Wrap >= 0;
}
