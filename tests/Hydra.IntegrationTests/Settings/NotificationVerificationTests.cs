using Hydra.Infrastructure.Notification.Email.Setting;
using Hydra.Infrastructure.Notification.Sms.Setting;
using Hydra.Infrastructure.Notification.Verification;

namespace Hydra.IntegrationTests.Settings;

public class NotificationVerificationTests
{
    private sealed class Fake : INotificationProbe
    {
        public List<string?> Recipients { get; } = [];
        public Task<string> SmtpAsync(SmtpOptions options, string? recipient, CancellationToken token)
        {
            Recipients.Add(recipient);
            return Task.FromResult(recipient == null ? "ProbeSmtp" : "ProbeEmailSent");
        }
        public Task<string> ImapAsync(ImapOptions options, CancellationToken token) =>
            throw new IOException("sensitive provider response");
        public Task<string> SmsAsync(SmsOptions options, string? recipient, CancellationToken token)
        {
            Recipients.Add(recipient);
            return Task.FromResult(recipient == null ? "ProbeSms" : "ProbeSmsSent");
        }
    }

    [Fact]
    public async Task ChecksAndSendsHaveSeparateLimitsAndValidateRecipients()
    {
        var fake = new Fake();
        var verifier = new NotificationVerifier(fake, new VerificationCooldown());
        var smtp = new SmtpOptions { IsEnabled = true, Server = "mail.example.org", Username = "user@example.org", Password = "test" };
        var sms = new SmsOptions { IsEnabled = true, AccountSid = "AC" + new string('1',32),
            AuthToken = new string('2',32), FromNumber = "+14155550121" };
        (await verifier.VerifyAsync(smtp, "invalid", default)).Success.ShouldBeFalse();
        (await verifier.VerifyAsync(sms, "123", default)).Success.ShouldBeFalse();
        (await verifier.VerifyAsync(smtp, null, default)).Key.ShouldBe("ProbeSmtp");
        (await verifier.VerifyAsync(smtp, null, default)).Key.ShouldBe("ProbeSlow");
        (await verifier.VerifyAsync(smtp, "to@example.org", default)).Success.ShouldBeTrue();
        (await verifier.VerifyAsync(smtp, "other@example.org", default)).Key.ShouldBe("ProbeSendSlow");
        (await verifier.VerifyAsync(sms, null, default)).Key.ShouldBe("ProbeSms");
        (await verifier.VerifyAsync(sms, "+14155550122", default)).Success.ShouldBeTrue();
        fake.Recipients.ShouldBe(new string?[] { null, "to@example.org", null, "+14155550122" });
    }

    [Fact]
    public async Task ImapRejectsSendsAndHidesProviderDetails()
    {
        var verifier = new NotificationVerifier(new Fake(), new VerificationCooldown());
        var imap = new ImapOptions { IsEnabled = true, Server = "mail.example.org", Username = "user", Password = "test" };
        (await verifier.VerifyAsync(imap, "to@example.org", default)).Key.ShouldBe("SettingInvalid");
        (await verifier.VerifyAsync(imap, null, default)).Key.ShouldBe("ProbeFailed");
    }
}
