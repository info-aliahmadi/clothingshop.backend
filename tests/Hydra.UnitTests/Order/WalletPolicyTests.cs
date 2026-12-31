using Hydra.Kernel.Enums;
using Hydra.Order.Core.Models;

namespace Hydra.UnitTests.Order;

public class WalletPolicyTests
{
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void ProfileVisibilityFollowsFeatureSwitches(bool enabled, bool cards, bool visible)
    {
        var policy = new WalletPolicy(new() { Enabled = enabled }, new() { Enabled = cards }, CurrencyType.Toman, false);
        Assert.Equal(enabled, policy.Enabled);
        Assert.Equal(visible, policy.GiftCardsEnabled);
    }

    [Fact]
    public void OfflineShopCanRedeemAndWithdrawButCannotSell()
    {
        var policy = new WalletPolicy(new(), new(), CurrencyType.Toman, false);
        Assert.True(policy.AllowRedemption);
        Assert.True(policy.Withdrawal.Accepts(50000));
        Assert.False(policy.Withdrawal.Accepts(50000.1m));
        Assert.False(policy.TopUp.Enabled);
        Assert.False(policy.GiftCard.Enabled);
    }

    [Fact]
    public void FullPaymentAndSeparateCurrencyLimits()
    {
        var policy = new WalletPolicy(new() { AllowPartialPayment = false },
            new() { MinimumAmount = 10, MaximumAmount = 25 }, CurrencyType.Dollar, true);
        Assert.False(policy.CanApply(5, 10));
        Assert.True(policy.CanApply(10, 10));
        Assert.True(policy.TopUp.Accepts(0.01m));
        Assert.False(policy.GiftCard.Accepts(9.99m));
        Assert.False(policy.GiftCard.Accepts(10.001m));
        Assert.Equal(new decimal[] { 10, 25 }, policy.GiftCard.Presets);
        Assert.False(policy.Withdrawal.Enabled);
    }

    [Fact]
    public void DisabledRedemptionPreventsNewSales()
    {
        var policy = new WalletPolicy(new(), new() { AllowRedemption = false }, CurrencyType.Euro, true);
        Assert.False(policy.GiftCard.Enabled);
        Assert.False(policy.AllowRedemption);
        Assert.True(policy.TopUp.Enabled);
    }

    [Fact]
    public void CurrencyChangeStopsNewSalesButAllowsRedemption()
    {
        var policy = new WalletPolicy(new() { Currency = "IRT" }, new() { Currency = "IRT" }, CurrencyType.Dollar, true, true);
        Assert.False(policy.TopUp.Enabled);
        Assert.False(policy.GiftCard.Enabled);
        Assert.True(policy.AllowRedemption);
    }

    [Fact]
    public void EmailRequiresSmtpAndDuplicatePresetsAreInvalid()
    {
        Assert.False(new WalletPolicy(new(), new(), CurrencyType.Dollar, true).AllowEmailDelivery);
        Assert.True(new WalletPolicy(new(), new(), CurrencyType.Dollar, true, true).AllowEmailDelivery);
        Assert.False(new Hydra.Order.Core.Models.Settings.GiftCardOptions { Currency = "USD", Presets = [5,5] }.IsValid());
    }
}
