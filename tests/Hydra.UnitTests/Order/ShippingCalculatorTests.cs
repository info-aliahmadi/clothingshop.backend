using Hydra.Order.Core.Models.Settings;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Interfaces.Shipping;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Order.Api.Services.Shipping;
using Hydra.Order.Core.Models;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Hydra.UnitTests.Order;

public class ShippingCalculatorTests
{
    private static ShippingCalculator Calculator(ShippingOptions settings, string currency = "USD")
    {
        var shipping = Substitute.For<IShippingSettingService>();
        shipping.Current.Returns(settings);
        var checkout = Substitute.For<IOptionsSnapshot<CheckoutSettings>>();
        checkout.Value.Returns(new CheckoutSettings { Currency = currency });
        return new ShippingCalculator(shipping, checkout);
    }

    [Theory]
    [InlineData(ShippingPaymentMode.PayOnDelivery, true, false)]
    [InlineData(ShippingPaymentMode.PayNow, false, true)]
    [InlineData(ShippingPaymentMode.CustomerChoice, false, false)]
    [InlineData(ShippingPaymentMode.CustomerChoice, true, true)]
    public void FixedRateWithoutThresholdHonorsTheShopPolicy(ShippingPaymentMode mode, bool requested, bool expected)
    {
        var quote = Calculator(new() { Policy = ShippingPolicy.FixedRate, Cost = 4.75m, PaymentMode = mode })
            .Calculate(9999, requested);
        quote.Fee.ShouldBe(4.75m);
        quote.PayNow.ShouldBe(expected);
        quote.DueNow.ShouldBe(expected ? 4.75m : 0m);
    }

    [Fact]
    public void ThresholdIncludesTheExactDiscountedSubtotal()
    {
        var calculator = Calculator(new() { Policy = ShippingPolicy.FixedRate, Cost = 5, FreeShippingThreshold = 25 });
        calculator.Calculate(24.99m, true).Fee.ShouldBe(5);
        calculator.Calculate(25, true).Fee.ShouldBe(0);
        calculator.Calculate(30, true).Fee.ShouldBe(0);
        Calculator(new()).Calculate(1, false).Fee.ShouldBe(0);
    }

    [Fact]
    public void InvalidRatesCannotBeUsed()
    {
        var settings = new ShippingOptions { Policy = ShippingPolicy.FixedRate, Cost = 1.25m };
        Calculator(settings, "IRT").Available.ShouldBeFalse();
        Calculator(settings, "EUR").Available.ShouldBeTrue();
        settings.FreeShippingThreshold = 0;
        Calculator(settings).Available.ShouldBeFalse();
        settings.FreeShippingThreshold = null;
        settings.Cost = -1;
        Calculator(settings).Available.ShouldBeFalse();
        settings.Cost = 1.234m;
        Calculator(settings).Available.ShouldBeFalse();
    }
}
