using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;

namespace Hydra.Infrastructure.Notification.Sms.Setting;

public sealed class SmsSettingService(ISettingService settings)
    : FeatureSettingService<SmsOptions>(settings, Definition), ISmsSettingService
{
    public const string SmsSettingKey = "Settings.Sms";
    public static readonly SettingDefinition<SmsOptions> Definition = new(
        SmsSettingKey, "NotificationSetting:SmsSetting", SettingStorage.Database, IsEncrypted: true,
        Validate: x => !x.IsEnabled || (!string.IsNullOrWhiteSpace(x.AccountSid) &&
            !string.IsNullOrWhiteSpace(x.AuthToken) && !string.IsNullOrWhiteSpace(x.FromNumber)));
}
