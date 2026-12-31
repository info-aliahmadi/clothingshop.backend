using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;
using Hydra.Order.Core.Models.Settings;
using Hydra.Order.Core.Interfaces.Settings;
namespace Hydra.Order.Api.Services.Settings;

public sealed class AbandonedCartSettingService(ISettingService settings)
    : FeatureSettingService<AbandonedCartOptions>(settings, Definition), IAbandonedCartSettingService
{
    public const string AbandonedCartSettingKey = "Settings.AbandonedCart";
    public static readonly SettingDefinition<AbandonedCartOptions> Definition = new(
        AbandonedCartSettingKey, "CrmSetting:AbandonedCartSetting", SettingStorage.Database,
        Validate: value => value.DelayHours is > 0 and <= 87600 && value.MaximumReminders >= 0 &&
            value.ReminderIntervalHours is > 0 and <= 87600);
}
