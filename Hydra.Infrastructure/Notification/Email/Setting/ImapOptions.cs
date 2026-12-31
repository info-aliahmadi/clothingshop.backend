namespace Hydra.Infrastructure.Notification.Email.Setting;

public sealed class ImapOptions
{
    public bool IsEnabled { get; set; }
    public string Server { get; set; } = "";
    public int Port { get; set; } = 993;
    public string Security { get; set; } = "SslOnConnect";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}
