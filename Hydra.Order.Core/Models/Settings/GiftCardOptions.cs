using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models.Settings;

public sealed class GiftCardOptions : AmountOptions
{
    public string? Currency { get; set; }
    public bool AllowPurchase { get; set; } = true;
    public bool AllowRedemption { get; set; } = true;
    public bool AllowEmailDelivery { get; set; } = true;
    public int ExpirationMonths { get; set; } = 24;

    public bool IsValid()
    {
        var unit = ShopCurrencies.Unit(Currency);
        return unit != CurrencyType.None && ExpirationMonths is >= 0 and <= 1200 && Valid(unit);
    }
}
