using Hydra.Ecommerce.Core.Enums;

namespace Hydra.Order.Core.Models.Settings;

/// <summary>One store-wide rate. An absent threshold never waives a fixed fee.</summary>
public sealed record ShippingOptions
{
    // Snapshot of the shop currency when saved. Never reinterpret old prices after a currency change.
    public string? Currency { get; init; }
    public ShippingMethod Method { get; set; } = ShippingMethod.Ground;
    public ShippingPolicy Policy { get; set; } = ShippingPolicy.Free;
    public decimal Cost { get; set; }
    public decimal? FreeShippingThreshold { get; set; }
    public ShippingPaymentMode PaymentMode { get; set; } = ShippingPaymentMode.CustomerChoice;

    public bool IsValid(string currency)
    {
        if (Currency != null && Currency != currency) return false;
        if (Method != ShippingMethod.Ground || !Enum.IsDefined(PaymentMode)) return false;
        if (Policy == ShippingPolicy.Free) return Cost == 0 && FreeShippingThreshold == null;

        var digits = currency switch { "IRT" => 0, "USD" or "EUR" => 2, _ => -1 };
        bool ValidAmount(decimal value) => digits >= 0 && value is > 0 and <= 99999999999999m &&
            decimal.Round(value, digits) == value;
        return Policy == ShippingPolicy.FixedRate && ValidAmount(Cost) &&
            (FreeShippingThreshold is not { } threshold || ValidAmount(threshold));
    }
}
