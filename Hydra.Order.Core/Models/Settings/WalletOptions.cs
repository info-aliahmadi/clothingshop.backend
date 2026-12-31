using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models.Settings;

public sealed class WalletOptions
{
    public string? Currency { get; set; }
    public bool Enabled { get; set; } = true;
    public bool AllowCheckout { get; set; } = true;
    public bool AllowPartialPayment { get; set; } = true;
    public AmountOptions TopUp { get; set; } = new();
    public AmountOptions Withdrawal { get; set; } = new();

    public bool IsValid()
    {
        var unit = ShopCurrencies.Unit(Currency);
        return unit != CurrencyType.None && TopUp?.Valid(unit) == true && Withdrawal?.Valid(unit) == true;
    }
}
