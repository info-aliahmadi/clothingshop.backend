using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;

namespace Hydra.Infrastructure.Notification.Email.Setting;

public sealed class ImapSettingService(ISettingService settings)
    : FeatureSettingService<ImapOptions>(settings, Definition), IImapSettingService
{
    public const string ImapSettingKey = "Settings.Imap";
    public static readonly SettingDefinition<ImapOptions> Definition = new(
        ImapSettingKey, "NotificationSetting:ImapSetting", SettingStorage.Database, IsEncrypted: true,
        Validate: x => !x.IsEnabled || (x.Port is > 0 and <= 65535 &&
            x.Security is "StartTls" or "SslOnConnect" &&
            Uri.CheckHostName(x.Server) != UriHostNameType.Unknown &&
            !string.IsNullOrWhiteSpace(x.Username) && !string.IsNullOrWhiteSpace(x.Password)),
        // Honor existing environment overrides during first read and reset.
        LegacyPaths: new Dictionary<string, string>
        {
            ["IsEnabled"] = "NotificationSetting:EmailSetting:IsEnabled",
            ["Server"] = "NotificationSetting:EmailSetting:ImapServer",
            ["Port"] = "NotificationSetting:EmailSetting:ImapPort",
            ["Username"] = "NotificationSetting:EmailSetting:ImapUsername",
            ["Password"] = "NotificationSetting:EmailSetting:ImapPassword",
        });
}
