using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Resources;
using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;

namespace Hydra.Order.Api.Services.Settings;

public sealed class PaymentSettingService(ISettingService settings, IConfiguration configuration,
    PaymentProviderCatalog catalog, IShopSettingService shop, IStringLocalizer<SharedResource> text)
    : FeatureSettingService<PaymentOptions>(settings, CreateDefinition(configuration)), IPaymentSettingService
{
    public const string PaymentSettingKey = "Settings.Payment";
    public const string Section = "Authentication:Payment";

    // Read only the existing selector. Never bind a gateway's credential section to a database model.
    public static SettingDefinition<PaymentOptions> CreateDefinition(IConfiguration configuration) =>
        new(PaymentSettingKey, Section, SettingStorage.Database,
            Validate: value => value.Provider == null || Known(value.Provider),
            Defaults: () => new PaymentOptions
            {
                Provider = configuration[Section + ":Provider"] is { } name && Known(name) ? name : null
            });

    private static bool Known(string name) => Enum.GetNames<PaymentProvider>().Contains(name);

    public override Task<Result> SaveAsync(PaymentOptions options, CancellationToken token = default,
        string? revision = null)
    {
        if (options.Provider != null && catalog.Resolve(options.Provider, shop.Current.Unit) == null)
            return Task.FromResult(new Result { Status = ResultStatusEnum.InvalidValidation,
                Message = text["PaymentProviderUnavailable"] });
        return base.SaveAsync(options, token, revision);
    }
}
