using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Hydra.Infrastructure.Notification.Email.Setting;
using Hydra.Infrastructure.Notification.Sms.Setting;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Hydra.Infrastructure.Notification.Verification;

public sealed class NotificationProbe(HttpClient client) : INotificationProbe
{
    public async Task<string> SmtpAsync(SmtpOptions options, string? recipient, CancellationToken token)
    {
        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(options.Server, options.Port, Enum.Parse<SecureSocketOptions>(options.Security), token);
        await smtp.AuthenticateAsync(options.Username, options.Password, token);
        if (recipient == null) return "ProbeSmtp";

        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress("", options.Username));
        message.To.Add(new MailboxAddress("", recipient));
        message.Subject = "Hydra SMTP test";
        message.Body = new TextPart("plain") { Text = "This is a test email from Hydra notification settings." };
        await smtp.SendAsync(message, token);
        return "ProbeEmailSent";
    }

    public async Task<string> ImapAsync(ImapOptions options, CancellationToken token)
    {
        // Do not call ReceiveEmail: normal synchronization fetches messages and changes their flags.
        using var imap = new ImapClient();
        await imap.ConnectAsync(options.Server, options.Port, Enum.Parse<SecureSocketOptions>(options.Security), token);
        await imap.AuthenticateAsync(options.Username, options.Password, token);
        await imap.Inbox.OpenAsync(FolderAccess.ReadOnly, token);
        return "ProbeImap";
    }

    public async Task<string> SmsAsync(SmsOptions options, string? recipient, CancellationToken token)
    {
        var account = "https://api.twilio.com/2010-04-01/Accounts/" + options.AccountSid;
        using var request = recipient == null
            ? new HttpRequestMessage(HttpMethod.Get, account + ".json")
            : new HttpRequestMessage(HttpMethod.Post, account + "/Messages.json")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string,string>
                {
                    ["From"] = options.FromNumber, ["To"] = recipient,
                    ["Body"] = "This is a test SMS from Hydra notification settings."
                })
            };
        var bytes = Encoding.ASCII.GetBytes(options.AccountSid + ":" + options.AuthToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(bytes));
        using var response = await client.SendAsync(request, token);
        if ((int)response.StatusCode is 401 or 403) return "ProbeLogin";
        if (!response.IsSuccessStatusCode) return "ProbeFailed";
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(token));
        var status = json.RootElement.GetProperty("status").GetString();
        if (recipient == null) return status == "active" ? "ProbeSms" : "ProbeFailed";
        return status is "queued" or "accepted" or "sending" or "sent" or "delivered"
            ? "ProbeSmsSent" : "ProbeFailed";
    }
}
