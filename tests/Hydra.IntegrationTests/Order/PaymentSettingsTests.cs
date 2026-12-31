using System.Net;
using System.Text.Json;
using Hydra.Ecommerce.Core.Enums;
using Hydra.IntegrationTests.Infrastructure;
using Hydra.Kernel.Setting.Interface;
using Hydra.Order.Api.Services;
using Hydra.Order.Api.Services.Settings;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models.Paypal;
using Hydra.Order.Core.Models.Settings;
using Hydra.Order.Core.Models.Zarinpal;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.IntegrationTests.Order;

public class PaymentSettingsTests(PostgresFixture postgres) : ApiTest(postgres)
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.PostConfigure<PayPalOptions>(p =>
        {
            p.ClientId = "private-client";
            p.ClientSecret = "private-secret";
            p.CallbackUrl = "https://shop.test/paypal";
        });
        services.PostConfigure<ZarinpalOptions>(z =>
        {
            z.BaseUrl = "https://sandbox.zarinpal.com";
            z.CallbackUrl = "https://shop.test/zarinpal";
            z.MerchantId = "private-merchant";
        });
    }

    [Fact]
    public async Task SelectionIsRevisionCheckedAndOnlyCompatibleProvidersReachCheckout()
    {
        await WithServiceAsync<IPaymentSettingService>(async service =>
        {
            var revision = service.Snapshot.Revision;
            (await service.SaveAsync(new() { Provider = "Unknown" }, revision: revision)).Succeeded.ShouldBeFalse();
            (await service.SaveAsync(new() { Provider = "PayPal" }, revision: revision)).Succeeded.ShouldBeFalse();
            (await service.SaveAsync(new() { Provider = "Zarinpal" }, revision: revision)).Succeeded.ShouldBeTrue();
            (await service.ResetAsync(revision: revision)).Succeeded.ShouldBeFalse();
        });
        await CheckGateway(PaymentProvider.Zarinpal);
        await WithServiceAsync<IShopSettingService>(async service =>
        {
            var shop = service.Current;
            shop.DefaultCurrency = "USD";
            (await service.SaveAsync(shop)).Succeeded.ShouldBeTrue();
        });
        await CheckGateway(null);
        await WithServiceAsync<IPaymentSettingService>(async service =>
            (await service.SaveAsync(new() { Provider = "PayPal" })).Succeeded.ShouldBeTrue());
        await CheckGateway(PaymentProvider.PayPal);

        await WithServiceAsync<ISettingService>(settings =>
        {
            using var json = JsonDocument.Parse(settings.GetByKey(PaymentSettingService.PaymentSettingKey)!.Value);
            json.RootElement.EnumerateObject().Single().Name.ShouldBe("Provider");
            return Task.CompletedTask;
        });
        await WithServiceAsync<IPaymentSettingService>(async service =>
            (await service.SaveAsync(new())).Succeeded.ShouldBeTrue());
        await CheckGateway(null);
        await WithServiceAsync<IPaymentSettingService>(async service =>
            (await service.ResetAsync(revision: service.Snapshot.Revision)).Succeeded.ShouldBeTrue());
    }

    private Task CheckGateway(PaymentProvider? provider) => WithServiceAsync<CheckoutGateway>(gateway =>
    {
        gateway.Provider.ShouldBe(provider);
        return Task.CompletedTask;
    });

    [Fact]
    public async Task AdminRoutesRequireSignInAndReadinessNeverSerializesCredentials()
    {
        const string path = "/Order/PaymentSettings";
        (await Client.GetAsync(path)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        foreach (var suffix in new[] { "", "/Reset" })
            (await Client.PostAsync(path + suffix, new StringContent("{}", System.Text.Encoding.UTF8, "application/json")))
                .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await WithServiceAsync<PaymentProviderCatalog>(catalog =>
        {
            var status = catalog.Describe(Hydra.Kernel.Enums.CurrencyType.Toman);
            status.Single(x => x.Compatible).Name.ShouldBe("Zarinpal");
            status.Single(x => x.Name == "PayPal").Currencies.ShouldBe(new[] { "USD", "EUR" });
            var json = JsonSerializer.Serialize(status);
            json.ShouldNotContain("private-");
            json.ShouldNotContain("https://");
            return Task.CompletedTask;
        });
    }
}
