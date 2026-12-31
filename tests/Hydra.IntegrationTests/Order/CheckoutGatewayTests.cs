using Hydra.Infrastructure.Notification.Email.Setting;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models.Settings;
using Hydra.Order.Core.Interfaces.Shipping;
using NSubstitute;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Order.Api.Endpoints;
using Hydra.Order.Api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.IntegrationTests.Order;

public class CheckoutGatewayTests
{
    [Theory]
    [InlineData("IRT", Hydra.Kernel.Enums.CurrencyType.Toman)]
    [InlineData("IRR", Hydra.Kernel.Enums.CurrencyType.Rial)]
    [InlineData("IQD", Hydra.Kernel.Enums.CurrencyType.Dinar)]
    [InlineData("USD", Hydra.Kernel.Enums.CurrencyType.Dollar)]
    [InlineData("EUR", Hydra.Kernel.Enums.CurrencyType.Euro)]
    public void ShopAndCheckoutShareUnit(string code, Hydra.Kernel.Enums.CurrencyType expected)
    {
        new ShopOptions { DefaultCurrency = code }.Unit.ShouldBe(expected);
        new Hydra.Order.Core.Models.CheckoutSettings { Currency = code }.Unit.ShouldBe(expected);
    }

    // Exercise the real registrations, including single-provider installations.
    [Theory]
    [InlineData("Online", "PayPal", "USD", true, false, PaymentProvider.PayPal)]
    [InlineData("Online", "PayPal", "EUR", true, true, PaymentProvider.PayPal)]
    [InlineData("Online", "Zarinpal", "IRT", false, true, PaymentProvider.Zarinpal)]
    [InlineData("Online", "PayPal", "USD", false, true, null)]
    [InlineData("Online", "Zarinpal", "IRT", true, false, null)]
    [InlineData("Online", "PayPal", "IRT", true, true, null)]
    [InlineData("Online", "Zarinpal", "EUR", true, true, null)]
    [InlineData("BankTransfer", "PayPal", "USD", true, true, null)]
    [InlineData("Online", "Unknown", "IRT", true, true, null)]
    [InlineData("Online", null, "IRT", true, true, null)]
    public void OnlyTheSelectedCompatibleProviderCanEnableCheckout(
        string method, string? provider, string currency, bool paypal, bool zarinpal, PaymentProvider? expected)
    {
        const string section = "Authentication:Payment:";
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [section + "Method"] = method,
            [section + "Provider"] = provider,
            [section + "Currency"] = currency,
            [section + "PayPal:ClientId"] = "demo",
            [section + "PayPal:ClientSecret"] = paypal ? "dummy" : null,
            [section + "PayPal:CallbackUrl"] = "https://shop.test/paypal",
            [section + "Zarinpal:MerchantId"] = zarinpal ? "merchant" : null,
            [section + "Zarinpal:BaseUrl"] = "https://sandbox.zarinpal.com",
            [section + "Zarinpal:CallbackUrl"] = "https://shop.test/zarinpal"
        }).Build();
        var services = new ServiceCollection();
        new OrderModule().RegisterModules(services, configuration);
        // Use the deployment default without requiring a database in this registration test.
        var selection = Substitute.For<IPaymentSettingService>();
        selection.Current.Returns(Hydra.Order.Api.Services.Settings.PaymentSettingService
            .CreateDefinition(configuration).Defaults!());
        services.AddSingleton(selection);
        var shop = Substitute.For<IShopSettingService>();
        shop.Current.Returns(new ShopOptions { DefaultCurrency = currency });
        services.AddSingleton(shop);
        var wrapping = Substitute.For<IGiftWrapSettingService>();
        wrapping.Current.Returns(new GiftWrapOptions());
        services.AddSingleton(wrapping);
        var rates = Substitute.For<IShippingSettingService>();
        rates.Current.Returns(new ShippingOptions());
        services.AddSingleton(rates);
        var wallet = Substitute.For<IWalletSettingService>();
        wallet.Snapshot.Returns(new SettingSnapshot<WalletOptions>(new(), "1"));
        services.AddSingleton(wallet);
        var cards = Substitute.For<IGiftCardSettingService>();
        cards.Snapshot.Returns(new SettingSnapshot<GiftCardOptions>(new(), "1"));
        services.AddSingleton(cards);
        var smtp = Substitute.For<ISmtpSettingService>();
        smtp.Snapshot.Returns(new SettingSnapshot<SmtpOptions>(new(), "1"));
        services.AddSingleton(smtp);
        using var root = services.BuildServiceProvider();
        using var scope = root.CreateScope();
        var gateway = scope.ServiceProvider.GetRequiredService<CheckoutGateway>();
        gateway.Provider.ShouldBe(expected);
        gateway.Method.ShouldBe(expected.HasValue ? PaymentMethod.Online : (PaymentMethod?)null);
    }
}
