namespace Hydra.Infrastructure.Notification.Sms.Setting;

public sealed class SmsOptions
{
    public bool IsEnabled { get; set; }
    public string AccountSid { get; set; } = "";
    public string FromNumber { get; set; } = "";
    public string AuthToken { get; set; } = "";
}
