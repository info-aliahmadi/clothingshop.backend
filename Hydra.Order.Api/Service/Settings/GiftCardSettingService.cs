using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models;
using Hydra.Order.Core.Models.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Hydra.Order.Api.Services.Settings;

public sealed class GiftCardSettingService(ISettingService store, IConfiguration config, IOptionsSnapshot<CheckoutSettings> checkout)
    : FeatureSettingService<GiftCardOptions>(store, Definition(config, checkout.Value.Currency)), IGiftCardSettingService
{
    public const string GiftCardSettingKey = "Settings.GiftCard";

    // Stamp legacy defaults once. An installer-supplied currency must survive later shop changes.
    private static SettingDefinition<GiftCardOptions> Definition(IConfiguration config, string currency) =>
        new(GiftCardSettingKey, "GiftCard", SettingStorage.Database,
            Defaults: () => config.GetSection("GiftCard").Get<GiftCardOptions>() ?? new(),
            PrepareDefaults: value =>
            {
                value.Currency ??= currency;
                return value;
            },
            Validate: value => value.IsValid());
}
