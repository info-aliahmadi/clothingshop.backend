using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;

namespace Hydra.Infrastructure.Notification.Email.Setting;

public sealed class SmtpSettingService(ISettingService settings)
    : FeatureSettingService<SmtpOptions>(settings, Definition), ISmtpSettingService
{
    public const string SmtpSettingKey = "Settings.Smtp";
    public static readonly SettingDefinition<SmtpOptions> Definition = new(
        SmtpSettingKey, "NotificationSetting:SmtpSetting", SettingStorage.Database, IsEncrypted: true,
        Validate: x => !x.IsEnabled || (x.Port is > 0 and <= 65535 &&
            x.Security is "StartTls" or "SslOnConnect" &&
            Uri.CheckHostName(x.Server) != UriHostNameType.Unknown &&
            !string.IsNullOrWhiteSpace(x.Username) && !string.IsNullOrWhiteSpace(x.Password)),
        // Honor existing environment overrides during first read and reset.
        LegacyPaths: new Dictionary<string, string>
        {
            ["IsEnabled"] = "NotificationSetting:EmailSetting:IsEnabled",
            ["Server"] = "NotificationSetting:EmailSetting:SmtpServer",
            ["Port"] = "NotificationSetting:EmailSetting:SmtpPort",
            ["Username"] = "NotificationSetting:EmailSetting:SmtpUsername",
            ["Password"] = "NotificationSetting:EmailSetting:SmtpPassword",
        });
}
