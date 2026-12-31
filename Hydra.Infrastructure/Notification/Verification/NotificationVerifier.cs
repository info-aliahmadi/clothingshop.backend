using System.Net.Mail;
using System.Text.RegularExpressions;
using Hydra.Infrastructure.Notification.Email.Setting;
using Hydra.Infrastructure.Notification.Sms.Setting;
using MailKit.Security;

namespace Hydra.Infrastructure.Notification.Verification;

// No database writes or outbox entries. Each test uses a single, validated draft.
public interface INotificationProbe
{
    Task<string> SmtpAsync(SmtpOptions options, string? recipient, CancellationToken token);
    Task<string> ImapAsync(ImapOptions options, CancellationToken token);
    Task<string> SmsAsync(SmsOptions options, string? recipient, CancellationToken token);
}

public sealed record VerificationOutcome(string Key, bool Success = false);

public sealed class NotificationVerifier(INotificationProbe probe, VerificationCooldown cooldown)
{
    private static bool Email(string? value) => value is { Length: > 0 and <= 254 }
        && !value.Any(char.IsControl) && MailAddress.TryCreate(value, out var mail) && mail.Address == value;

    private static bool Phone(string? value) => Regex.IsMatch(value ?? "", @"\A\+[1-9][0-9]{6,14}\z");

    public async Task<VerificationOutcome> VerifyAsync(object draft, string? recipient, CancellationToken token)
    {
        // A null recipient is always a connection check, never a delivery.
        Func<CancellationToken, Task<string>> run;
        switch (draft)
        {
            case SmtpOptions smtp when smtp.IsEnabled && SmtpSettingService.Definition.Validate!(smtp):
                if (recipient != null && (!Email(recipient) || !Email(smtp.Username)))
                    return new("ProbeEmailInvalid");
                run = ct => probe.SmtpAsync(smtp, recipient, ct);
                break;
            case ImapOptions imap when imap.IsEnabled && recipient == null && ImapSettingService.Definition.Validate!(imap):
                run = ct => probe.ImapAsync(imap, ct);
                break;
            case SmsOptions sms when sms.IsEnabled && SmsSettingService.Definition.Validate!(sms):
                if (!Regex.IsMatch(sms.AccountSid, @"\AAC[0-9a-fA-F]{32}\z") ||
                    !Regex.IsMatch(sms.AuthToken, @"\A[0-9a-fA-F]{32}\z") ||
                    !Phone(sms.FromNumber) || recipient != null && !Phone(recipient))
                    return new("ProbeSmsInvalid");
                run = ct => probe.SmsAsync(sms, recipient, ct);
                break;
            default: return new("SettingInvalid");
        }

        if (!cooldown.TryStart(draft.GetType(), recipient != null))
            return new(recipient == null ? "ProbeSlow" : "ProbeSendSlow");

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            var key = await run(limit.Token);
            return new(key, key is "ProbeSmtp" or "ProbeImap" or "ProbeSms" or "ProbeEmailSent" or "ProbeSmsSent");
        }
        // Provider exceptions can contain sensitive account details. Only expose known resource keys.
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            return new(ex switch
            {
                OperationCanceledException => "ProbeTimeout",
                SslHandshakeException => "ProbeTls",
                AuthenticationException => "ProbeLogin",
                _ => "ProbeFailed"
            });
        }
    }
}

// Bound the number of outbound requests across admins, even when recipients change.
public sealed class VerificationCooldown
{
    private readonly Dictionary<(Type, bool), long> next = new();
    public bool TryStart(Type channel, bool send)
    {
        lock (next)
        {
            var now = Environment.TickCount64;
            if (next.TryGetValue((channel, send), out var until) && now < until) return false;
            next[(channel, send)] = now + (send ? 30000 : 5000);
            return true;
        }
    }
}
