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

public sealed class WalletSettingService(ISettingService store, IConfiguration config, IOptionsSnapshot<CheckoutSettings> checkout)
    : FeatureSettingService<WalletOptions>(store, Definition(config, checkout.Value.Currency)), IWalletSettingService
{
    public const string WalletSettingKey = "Settings.Wallet";

    // Stamp legacy defaults once. An installer-supplied currency must survive later shop changes.
    private static SettingDefinition<WalletOptions> Definition(IConfiguration config, string currency) =>
        new(WalletSettingKey, "Wallet", SettingStorage.Database,
            Defaults: () => config.GetSection("Wallet").Get<WalletOptions>() ?? new(),
            PrepareDefaults: value =>
            {
                value.Currency ??= currency;
                return value;
            },
            Validate: value => value.IsValid());
}
