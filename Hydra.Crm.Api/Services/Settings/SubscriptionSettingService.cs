using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;
using Hydra.Crm.Core.Models.Settings;
using Hydra.Crm.Core.Interfaces.Settings;
namespace Hydra.Crm.Api.Services.Settings;

public sealed class SubscriptionSettingService(ISettingService settings)
    : FeatureSettingService<SubscriptionOptions>(settings, Definition), ISubscriptionSettingService
{
    public const string SubscriptionSettingKey = "Settings.Subscription";
    public static readonly SettingDefinition<SubscriptionOptions> Definition = new(
        SubscriptionSettingKey, "CrmSetting:SubscriptionSetting", SettingStorage.Database,
        Validate: value => value.DefaultLabelId > 0);
}
