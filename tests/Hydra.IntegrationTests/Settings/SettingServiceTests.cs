using Hydra.Infrastructure.Notification.Email.Setting;
using Hydra.Infrastructure.Notification.Sms.Setting;
using System.Text.Json;
using System.Text.Json.Nodes;
using Hydra.Infrastructure.Setting;
using Hydra.IntegrationTests.Infrastructure;
using Hydra.Kernel.Setting.Domain;
using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;

using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.IntegrationTests.Settings;

public class SettingServiceTests(PostgresFixture postgres) : ApiTest(postgres)
{
    [Fact]
    public async Task ChangingCurrencyDoesNotRelabelOldShippingAmounts()
    {
        await WithServiceAsync<IShippingSettingService>(async service =>
        {
            var rate = await service.GetAsync();
            rate.Currency.ShouldBe("IRT");
        });
        await WithServiceAsync<IShopSettingService>(async shop =>
        {
            var value = shop.Current;
            value.DefaultCurrency = "USD";
            (await shop.SaveAsync(value, revision: shop.Snapshot.Revision)).Succeeded.ShouldBeTrue();
        });
        var profile = JsonNode.Parse(await Client.GetStringAsync("/Setting/Shop"))!["data"]!;
        profile["defaultCurrency"]!.ToString().ShouldBe("USD");
        profile["currencyType"]!.GetValue<int>().ShouldBe((int)Hydra.Kernel.Enums.CurrencyType.Dollar);
        var shipping = JsonNode.Parse(await Client.GetStringAsync("/Order/Shipping"))!["data"]!;
        shipping["shippingAvailable"]!.GetValue<bool>().ShouldBeFalse();
        shipping["shippingCost"]!.GetValue<decimal>().ShouldBe(0);
        shipping["freeShippingThreshold"].ShouldBeNull();
    }

    [Fact]
    public async Task NotificationChannelsHaveSeparateProtectedSettings()
    {
        foreach (var channel in new[] { "Smtp", "Imap", "Sms" })
            (await Client.GetAsync("/Setting/Notifications/" + channel)).StatusCode
                .ShouldBe(System.Net.HttpStatusCode.Unauthorized);

        foreach (var channel in new[] { "Smtp", "Imap", "Sms" })
            (await Client.PostAsync("/Setting/Notifications/" + channel + "/Verify", new StringContent("{}", System.Text.Encoding.UTF8, "application/json")))
                .StatusCode.ShouldBe(System.Net.HttpStatusCode.Unauthorized);

        const string secret = "local-test-credential";
        await WithServiceAsync<ISettingService>(async settings =>
        {
            var smtp = new SmtpOptions { IsEnabled = true, Server = "mail.example.org",
                Username = "user@example.org", Password = secret };
            (await settings.SaveAsync(SmtpSettingService.Definition, smtp)).Succeeded.ShouldBeTrue();
            smtp.Security = "None";
            (await settings.SaveAsync(SmtpSettingService.Definition, smtp)).Succeeded.ShouldBeFalse();
            (await settings.SaveAsync(ImapSettingService.Definition, new ImapOptions { Password = secret })).Succeeded.ShouldBeTrue();
            (await settings.SaveAsync(SmsSettingService.Definition, new SmsOptions { AuthToken = secret })).Succeeded.ShouldBeTrue();
            foreach (var key in new[] { "Settings.Smtp", "Settings.Imap", "Settings.Sms" })
                settings.GetAll().Single(row => row.Key == key).Value.ShouldNotContain(secret);
        });
        await WithServiceAsync<ISettingService>(settings =>
        {
            settings.Get(SmtpSettingService.Definition).Password.ShouldBe(secret);
            settings.Get(ImapSettingService.Definition).IsEnabled.ShouldBeFalse();
            settings.Get(SmsSettingService.Definition).AuthToken.ShouldBe(secret);
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task PublicProfileExcludesAdministrativeSettings()
    {
        foreach (var path in new[] { "/Setting/General/CurrencyImpact", "/Setting/General/Shop", "/Setting/General/Choices", "/Setting/Order/Expiry" })
            (await Client.GetAsync(path)).StatusCode.ShouldBe(System.Net.HttpStatusCode.Unauthorized);
        var profile = JsonNode.Parse(await Client.GetStringAsync("/Setting/Shop"))!["data"]!.AsObject();
        profile["currencyType"]!.GetValue<int>().ShouldBe((int)Hydra.Kernel.Enums.CurrencyType.Toman);
        profile["name"]!.ToString().ShouldBe("ClothShop");
        profile.ContainsKey("defaultCountryId").ShouldBeFalse();
    }

    [Fact]
    public async Task DisabledGiftWrappingIsUnavailableOnTheNextCheckout()
    {
        await WithServiceAsync<IGiftWrapSettingService>(async service =>
        {
            var revision = service.Snapshot.Revision;
            (await service.SaveAsync(new GiftWrapOptions { Enabled = false }, revision: revision)).Succeeded.ShouldBeTrue();
            (await service.ResetAsync(revision: revision)).Succeeded.ShouldBeFalse();
        });
        await WithServiceAsync<Hydra.Order.Api.Services.CheckoutGateway>(gateway =>
        {
            gateway.Settings.GiftWrapEnabled.ShouldBeFalse();
            gateway.Settings.Wrap.ShouldBe(0);
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task StartupAndFirstReadsPreserveExistingValuesAndResetUsesDefaults()
    {
        await WithServiceAsync<IServiceScopeFactory>(async scopes =>
        {
            var initializer = new SettingInitializer(scopes);
            await initializer.StartAsync(default);
            await WithServiceAsync<IOrderPolicySettingService>(async policy =>
            {
                policy.Current.UnpaidOrderExpiryMinutes.ShouldBe(30);
                (await policy.SaveAsync(new OrderPolicyOptions { UnpaidOrderExpiryMinutes = 0 })).Succeeded.ShouldBeFalse();
                (await policy.SaveAsync(new OrderPolicyOptions { UnpaidOrderExpiryMinutes = 90 })).Succeeded.ShouldBeTrue();
                policy.Current.UnpaidOrderExpiryMinutes.ShouldBe(90);
            });
            await initializer.StartAsync(default);
        });
        await WithServiceAsync<IOrderPolicySettingService>(async policy =>
        {
            policy.Current.UnpaidOrderExpiryMinutes.ShouldBe(90);
            (await policy.ResetAsync()).Succeeded.ShouldBeTrue();
            (await policy.GetAsync()).UnpaidOrderExpiryMinutes.ShouldBe(30);
        });
        await WithDatabaseAsync(async db =>
        {
            var rows = await db.Set<SiteSetting>().Where(x => x.Key.StartsWith("Settings.")).ToListAsync();
            rows.Select(row => row.Key).Distinct().Count().ShouldBe(rows.Count);
            rows.ShouldContain(row => row.Key == ShopSettingService.ShopSettingKey);
        });
    }

    [Fact]
    public async Task ConcurrentInitializationCreatesOneRecord()
    {
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => WithServiceAsync<IShopSettingService>(async shop =>
            (await shop.GetAsync()).DefaultCountryId.ShouldBe(100))));
        await WithDatabaseAsync(async db =>
            (await db.Set<SiteSetting>().CountAsync(row => row.Key == ShopSettingService.ShopSettingKey)).ShouldBe(1));
    }

    [Fact]
    public async Task CredentialsNeverEnterSettingsEvenWhenPersistenceIsRequested()
    {
        await WithServiceAsync<ISettingService>(async settings =>
        {
            foreach (var path in new[] { "ConnectionStrings:DefaultConnection", "Authentication.Payment.PayPal",
                "Authentication:Payment:Zarinpal", "PaymentSetting:PayPalSetting" })
            {
                var definition = new SettingDefinition<string>("Settings.Test", path, SettingStorage.Database,
                    Defaults: () => "deployment");
                (await settings.GetAsync(definition)).ShouldBe("deployment");
                (await settings.SaveAsync(definition, "unused")).Succeeded.ShouldBeFalse();
                (await settings.ResetAsync(definition)).Succeeded.ShouldBeFalse();
            }
            settings.Get(new SettingDefinition<string>("Settings.Config", "GeneralSetting.ShopSetting.Name"))
                .ShouldBe("ClothShop");
            settings.GetAll().ShouldNotContain(row => row.Key == "Settings.Test" || row.Key == "Settings.Config");
        });
    }

    [Fact]
    public async Task PreviousShopNamesUseDefaultLanguageAndSaveOneName()
    {
        await WithServiceAsync<IShopSettingService>(async shop =>
        {
            var previous = JsonSerializer.SerializeToNode(await shop.GetAsync())!.AsObject();
            previous.Remove("Name");
            previous["NameEn"] = "Old English";
            previous["NameFa"] = "فروشگاه";
            previous["NameAr"] = "متجر";
            await WithDatabaseAsync(async db =>
            {
                var row = await db.Set<SiteSetting>().SingleAsync(x => x.Key == ShopSettingService.ShopSettingKey);
                row.Value = previous.ToJsonString();
                await db.SaveChangesAsync();
            });
        });
        await WithServiceAsync<IShopSettingService>(async shop =>
        {
            var options = shop.Current;
            options.Name.ShouldBe("فروشگاه");
            (await shop.SaveAsync(options)).Succeeded.ShouldBeTrue();
        });
        await WithDatabaseAsync(async db =>
        {
            var json = (await db.Set<SiteSetting>().SingleAsync(x => x.Key == ShopSettingService.ShopSettingKey)).Value!;
            JsonNode.Parse(json)!.AsObject().Select(p => p.Key).Where(key => key.StartsWith("Name"))
                .ShouldBe(new[] { "Name" });
        });
    }

    [Fact]
    public async Task CorruptRowsAreNotSilentlyReplaced()
    {
        await WithDatabaseAsync(async db =>
        {
            db.Add(new SiteSetting { Key = ShopSettingService.ShopSettingKey, Value = "{broken" });
            await db.SaveChangesAsync();
        });
        await WithServiceAsync<IShopSettingService>(async shop =>
            await Should.ThrowAsync<InvalidOperationException>(async () => { await shop.GetAsync(); }));
        await WithDatabaseAsync(async db =>
            (await db.Set<SiteSetting>().SingleAsync(row => row.Key == ShopSettingService.ShopSettingKey)).Value.ShouldBe("{broken"));
    }
}
