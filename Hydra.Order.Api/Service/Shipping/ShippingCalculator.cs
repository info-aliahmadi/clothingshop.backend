using Hydra.Order.Core.Models.Settings;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Order.Core.Interfaces.Shipping;
using Hydra.Order.Core.Models;
using Microsoft.Extensions.Options;

namespace Hydra.Order.Api.Services.Shipping;

public sealed class ShippingCalculator(
    IShippingSettingService options,
    IOptionsSnapshot<CheckoutSettings> checkout) : IShippingCalculator
{
    public ShippingOptions Settings { get; } = options.Current;
    public string Revision => options.Snapshot.Revision;
    public bool Available => Settings.IsValid(checkout.Value.Currency);

    public ShippingQuote Calculate(decimal discountedSubtotal, bool payNow)
    {
        if (!Available) throw new InvalidOperationException("Invalid shipping configuration.");
        // Discounts apply before the threshold. Gift wrap and store credit never change eligibility.
        if (Settings.Policy == ShippingPolicy.Free ||
            (Settings.FreeShippingThreshold is { } threshold && discountedSubtotal >= threshold))
            return new(0, true);

        var collectNow = Settings.PaymentMode switch
        {
            ShippingPaymentMode.PayNow => true,
            ShippingPaymentMode.PayOnDelivery => false,
            ShippingPaymentMode.CustomerChoice => payNow,
            _ => throw new InvalidOperationException("Unsupported shipping payment mode.")
        };
        return new(Settings.Cost, collectNow);
    }
}
