using Hydra.Kernel.Enums;

using Hydra.Order.Core.Models.Settings;

namespace Hydra.Order.Core.Models;

public sealed record AmountPolicy(bool Enabled, decimal MinimumAmount, decimal MaximumAmount, int Precision, decimal[] Presets)
{
    public bool Accepts(decimal amount) => Enabled && amount > 0 && amount >= MinimumAmount &&
        amount <= MaximumAmount && decimal.Round(amount, Precision) == amount;
}

// Only new operations depend on current settings. Existing authorizations can still settle.
public sealed class WalletPolicy(WalletOptions wallet, GiftCardOptions cards, CurrencyType unit, bool online, bool smtp = false)
{
    // Profile visibility follows the feature switches even when online payments are unavailable.
    public bool Enabled => wallet.Enabled;
    public bool GiftCardsEnabled => wallet.Enabled && cards.Enabled;
    public bool AllowCheckout { get; } = wallet.Enabled && wallet.AllowCheckout && online;
    public bool AllowPartialPayment { get; } = wallet.Enabled && wallet.AllowCheckout && online && wallet.AllowPartialPayment;
    public AmountPolicy TopUp { get; } = wallet.TopUp.Resolve(unit, wallet.Enabled && online && Matches(wallet.Currency, unit));
    public AmountPolicy Withdrawal { get; } = wallet.Withdrawal.Resolve(unit, wallet.Enabled && unit == CurrencyType.Toman && Matches(wallet.Currency, unit));
    public AmountPolicy GiftCard { get; } = cards.Resolve(unit, wallet.Enabled && online && Matches(cards.Currency, unit) && cards.AllowPurchase &&
        cards.AllowRedemption && cards.ExpirationMonths is >= 0 and <= 1200);
    public bool AllowRedemption { get; } = wallet.Enabled && cards.Enabled && cards.AllowRedemption;
    public bool AllowEmailDelivery => smtp && GiftCard.Enabled && cards.AllowEmailDelivery;
    public int ExpirationMonths { get; } = cards.ExpirationMonths is >= 0 and <= 1200 ? cards.ExpirationMonths : 24;

    private static bool Matches(string? code, CurrencyType unit) => code == null || ShopCurrencies.Unit(code) == unit;

    public bool CanApply(decimal credit, decimal total) => AllowCheckout && (AllowPartialPayment || credit >= total);
}
