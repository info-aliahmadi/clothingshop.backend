namespace Hydra.Infrastructure.Notification.Email.Setting;

public sealed class SmtpOptions
{
    public bool IsEnabled { get; set; }
    public string Server { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Security { get; set; } = "StartTls";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}
