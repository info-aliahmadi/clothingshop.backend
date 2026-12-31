using Microsoft.Extensions.Configuration;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Resources;
using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models;
using Hydra.Order.Core.Models.Settings;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using System.Text.Json.Nodes;

namespace Hydra.Order.Api.Services.Settings;

public sealed class ShippingSettingService(ISettingService store, IConfiguration configuration,
    IOptionsSnapshot<CheckoutSettings> checkout, IStringLocalizer<SharedResource> text)
    : FeatureSettingService<ShippingOptions>(store, CreateDefinition(configuration, checkout.Value.Currency)), IShippingSettingService
{
    public const string ShippingSettingKey = "Settings.Shipping";
    public const string Section = "OrderSetting:ShippingSetting";
    private string Currency => checkout.Value.Currency;

    private static SettingDefinition<ShippingOptions> CreateDefinition(IConfiguration configuration, string currency)
    {
        // The installer may supply one flat rate. Otherwise use the shop's currency-specific defaults.
        var path = configuration[Section + ":Policy"] != null ? Section
            : configuration.GetSection("Shipping").Exists() ? "Shipping"
            : configuration.GetSection(Section + ":" + currency).Exists() ? Section + ":" + currency
            : Section + ":Default";

        return new(ShippingSettingKey, path, SettingStorage.Database,
            Validate: value => value.Currency != null && value.IsValid(value.Currency),
            Upgrade: UpgradeRate,
            PrepareDefaults: rate =>
            {
                if (path == Section || path == "Shipping") return rate with { Currency = currency };
                // Read pre-shipping installations only when no explicit rate has been supplied.
                var legacy = configuration.GetSection("Authentication:Payment");
                var cost = legacy.GetValue<decimal?>("ShippingCost") ?? rate.Cost;
                return rate with
                {
                    Currency = currency,
                    Cost = cost,
                    Policy = cost == 0 ? ShippingPolicy.Free : ShippingPolicy.FixedRate,
                    FreeShippingThreshold = cost == 0 ? null :
                        legacy.GetValue<decimal?>("FreeShippingThreshold") ?? rate.FreeShippingThreshold
                };
            });
    }

    private static void UpgradeRate(JsonObject payload)
    {
        // Older rows stored the same fields under Rate beside the currency stamp.
        if (payload["Rate"] is not JsonObject rate) return;
        foreach (var field in rate)
            if (field.Key != nameof(ShippingOptions.Currency)) payload[field.Key] = field.Value?.DeepClone();
        payload.Remove("Rate");
    }

    public override ShippingOptions Current => Snapshot.Value ?? new ShippingOptions { Policy = 0 };

    public override Task<Result> SaveAsync(ShippingOptions options, CancellationToken token = default, string? revision = null)
    {
        if (!options.IsValid(Currency))
            return Task.FromResult(new Result { Status = ResultStatusEnum.InvalidValidation, Message = text["InvalidShippingSettings"] });
        return base.SaveAsync(options with { Currency = Currency }, token, revision);
    }
}
