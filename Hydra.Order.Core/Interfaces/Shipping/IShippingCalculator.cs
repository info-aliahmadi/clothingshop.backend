using Hydra.Order.Core.Models.Settings;


namespace Hydra.Order.Core.Interfaces.Shipping;

// The fee is stored even when it is collected separately on delivery.
public readonly record struct ShippingQuote(decimal Fee, bool PayNow)
{
    public decimal DueNow => PayNow ? Fee : 0m;
}

public interface IShippingCalculator
{
    ShippingOptions Settings { get; }
    string Revision { get; }
    bool Available { get; }
    ShippingQuote Calculate(decimal discountedSubtotal, bool payNow);
}
