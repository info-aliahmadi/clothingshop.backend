using Hydra.Kernel.Setting.Domain;
using Hydra.Order.Api.Services.Settings;
using Hydra.Order.Core.Models.Settings;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Enum;
using Hydra.IntegrationTests.Infrastructure;
using Hydra.Kernel.Setting.Interface;
using Hydra.Order.Core.Interfaces.Shipping;
using Hydra.Order.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text.Json;

namespace Hydra.IntegrationTests.Order;

public class ShippingSettingsTests(PostgresFixture postgres) : ApiTest(postgres)
{
    protected override void ConfigureServices(IServiceCollection services) =>
        services.PostConfigure<CheckoutSettings>(options => options.Currency = "USD");

    [Fact]
    public async Task SavedRatesReachNewRequestsAndStaleChangesAreRejected()
    {
        var anonymous = await Client.GetAsync("/Order/ShippingSettings");
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await WithServiceAsync<IShippingSettingService>(async service =>
        {
            var revision = service.Snapshot.Revision;
            var input = service.Current with { Policy = ShippingPolicy.FixedRate, Cost = 4.25m,
                FreeShippingThreshold = 80m, PaymentMode = ShippingPaymentMode.PayOnDelivery };
            (await service.SaveAsync(input with { Cost = 1.234m }, default)).Succeeded.ShouldBeFalse();
            (await service.SaveAsync(input, revision: revision)).Succeeded.ShouldBeTrue();
            (await service.SaveAsync(input, revision: revision)).Succeeded.ShouldBeFalse();
        });
        using var json = JsonDocument.Parse(await Client.GetStringAsync("/Order/Shipping"));
        json.RootElement.GetProperty("data").GetProperty("shippingCost").GetDecimal().ShouldBe(4.25m);
        await WithServiceAsync<IShippingCalculator>(calculator =>
        {
            calculator.Calculate(79, true).ShouldBe(new ShippingQuote(4.25m, false));
            calculator.Calculate(80, true).Fee.ShouldBe(0m);
            return Task.CompletedTask;
        });
        await WithServiceAsync<IShippingSettingService>(async service =>
        {
            var free = service.Current with { Policy = ShippingPolicy.Free, Cost = 0, FreeShippingThreshold = null };
            (await service.SaveAsync(free, default)).Succeeded.ShouldBeTrue();
        });
    }

    [Fact]
    public async Task LegacyRateSurvivesUpgradeAndResetRestoresTheShopDefault()
    {
        await WithDatabaseAsync(async db =>
        {
            db.Add(new SiteSetting
            {
                Key = ShippingSettingService.ShippingSettingKey,
                Value = JsonSerializer.Serialize(new { Currency = "USD", Rate = new ShippingOptions
                {
                    Cost = 8, Policy = ShippingPolicy.FixedRate, FreeShippingThreshold = 90
                } })
            });
            await db.SaveChangesAsync();
        });
        await WithServiceAsync<IShippingSettingService>(async service =>
        {
            var options = await service.GetAsync();
            options.Cost.ShouldBe(8);
            options.Currency.ShouldBe("USD");
            (await service.SaveAsync(options with { Currency = "IRT" })).Succeeded.ShouldBeFalse();
            (await service.SaveAsync(options with { Cost = 7 })).Succeeded.ShouldBeTrue();
            service.Current.Cost.ShouldBe(7);
            (await service.ResetAsync()).Succeeded.ShouldBeTrue();
            service.Current.Policy.ShouldBe(ShippingPolicy.Free);
            service.Current.Cost.ShouldBe(0);
        });
    }

    [Fact]
    public async Task ProtectedSettingsRoundTripWithoutStoringPlaintext()
    {
        var key = new SettingDefinition<string>("Settings.PrivateTest", "GeneralSetting:ShopSetting:Name", SettingStorage.Database, IsEncrypted: true);
        await WithServiceAsync<ISettingService>(async store =>
            (await store.SaveAsync(key, "example-secret", store.Read(key).Revision, default)).Succeeded.ShouldBeTrue());
        await WithDatabaseAsync(db =>
        {
            db.Set<Hydra.Kernel.Setting.Domain.SiteSetting>().Single(x => x.Key == "Settings.PrivateTest")
                .Value!.ShouldNotContain("example-secret");
            return Task.CompletedTask;
        });
        await WithServiceAsync<ISettingService>(store =>
        {
            store.Read(key).Value.ShouldBe("example-secret");
            return Task.CompletedTask;
        });
    }
}
