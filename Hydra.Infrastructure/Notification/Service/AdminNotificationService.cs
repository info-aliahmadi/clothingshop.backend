using System.Net;
using System.Text;
using Hydra.Infrastructure.Notification.Email.Interface;
using Hydra.Infrastructure.Notification.Email.Service;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Infrastructure.Notification.Sms.Interface;
using Hydra.Infrastructure.Notification.Sms.Models;
using Hydra.Kernel.Setting.Interface;
using Microsoft.Extensions.Logging;
using EmailAddress = Hydra.Infrastructure.Notification.Email.Models.EmailAddress;
using EmailMessage = Hydra.Infrastructure.Notification.Email.Models.EmailMessage;

namespace Hydra.Infrastructure.Notification.Service
{
    public class AdminNotificationService : IAdminNotificationService
    {
        private const string KeyNotificationEmails = "NotificationEmails";
        private const string KeyNotifyNewMessage = "EnableEmailNotification";
        private const string KeyNotifyPaidOrder = "NotifyOnPaidOrder";
        private const string KeyNotifyNewCustomer = "NotifyOnNewCustomer";
        private const string KeyNotifyNewEmail = "NotifyOnNewEmail";

        private const string KeyNotificationPhones = "NotificationPhones";
        private const string KeyNotifySmsNewMessage = "EnableSmsNotification";
        private const string KeyNotifySmsPaidOrder = "NotifySmsOnPaidOrder";
        private const string KeyNotifySmsNewCustomer = "NotifySmsOnNewCustomer";
        private const string KeyNotifySmsNewEmail = "NotifySmsOnNewEmail";

        private readonly ISettingService _settingService;
        private readonly IEmailService _emailService;
        private readonly ISmsService _smsService;
        private readonly INotificationActivityService _activityService;
        private readonly ILogger<AdminNotificationService> _logger;

        public AdminNotificationService(
            ISettingService settingService,
            IEmailService emailService,
            ISmsService smsService,
            INotificationActivityService activityService,
            ILogger<AdminNotificationService> logger)
        {
            _settingService = settingService;
            _emailService = emailService;
            _smsService = smsService;
            _activityService = activityService;
            _logger = logger;
        }

        public async Task NotifyAsync(
            AdminNotificationEvent eventType,
            string subject,
            IEnumerable<(string Label, string Value)> rows,
            int? actorUserId = null,
            int? relatedUserId = null,
            string? relatedEntityType = null,
            int? relatedEntityId = null)
        {
            var rowList = rows?.ToList() ?? [];
            var emailSent = false;
            var smsSent = false;

            try
            {
                emailSent = SendEmail(eventType, subject, rowList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send admin email notification for {EventType}", eventType);
            }

            try
            {
                smsSent = SendSms(eventType, subject, rowList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send admin SMS notification for {EventType}", eventType);
            }

            var message = BuildSimpleText(subject, rowList);
            await _activityService.LogAsync(new NotificationActivityLog
            {
                Audience = NotificationActivityLog.AudienceAdmin,
                EventType = eventType.ToString(),
                Title = subject,
                Message = message,
                UserId = relatedUserId,
                ActorUserId = actorUserId,
                RelatedEntityType = relatedEntityType,
                RelatedEntityId = relatedEntityId,
                EmailSent = emailSent,
                SmsSent = smsSent,
            });
        }

        private bool SendEmail(
            AdminNotificationEvent eventType,
            string subject,
            List<(string Label, string Value)> rows)
        {
            if (!_emailService.IsEnabled())
                return false;

            if (!IsEmailEventEnabled(eventType))
                return false;

            var emails = GetNotificationEmails();
            if (emails.Length == 0)
                return false;

            var htmlBody = BuildSimpleHtml(subject, rows);
            foreach (var email in emails)
            {
                var message = new EmailMessage
                {
                    Subject = subject,
                    Content = htmlBody,
                };
                message.ToAddresses.Add(new EmailAddress { Address = email, Name = email });
                _emailService.Send(message);
            }

            return true;
        }

        private bool SendSms(
            AdminNotificationEvent eventType,
            string subject,
            List<(string Label, string Value)> rows)
        {
            if (!_smsService.IsEnabled())
                return false;

            if (!IsSmsEventEnabled(eventType))
                return false;

            var phones = GetNotificationPhones();
            if (phones.Length == 0)
                return false;

            var text = BuildSimpleText(subject, rows);
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var message = new SmsMessage { Text = text };
            foreach (var phone in phones)
                message.ToNumbers.Add(phone);

            _smsService.Send(message);
            return true;
        }

        private bool IsEmailEventEnabled(AdminNotificationEvent eventType)
        {
            var key = eventType switch
            {
                AdminNotificationEvent.NewMessage => KeyNotifyNewMessage,
                AdminNotificationEvent.PaidOrder => KeyNotifyPaidOrder,
                AdminNotificationEvent.GiftCardPurchased => KeyNotifyPaidOrder,
                AdminNotificationEvent.CreditTopUpPaid => KeyNotifyPaidOrder,
                AdminNotificationEvent.OrderReturnRequested => KeyNotifyPaidOrder,
                AdminNotificationEvent.NewCustomer => KeyNotifyNewCustomer,
                AdminNotificationEvent.NewEmail => KeyNotifyNewEmail,
                _ => null
            };

            if (key is null) return false;
            var value = _settingService.GetByKey(key)?.Value;
            return bool.TryParse(value, out var on) && on;
        }

        private bool IsSmsEventEnabled(AdminNotificationEvent eventType)
        {
            var key = eventType switch
            {
                AdminNotificationEvent.NewMessage => KeyNotifySmsNewMessage,
                AdminNotificationEvent.PaidOrder => KeyNotifySmsPaidOrder,
                AdminNotificationEvent.GiftCardPurchased => KeyNotifySmsPaidOrder,
                AdminNotificationEvent.CreditTopUpPaid => KeyNotifySmsPaidOrder,
                AdminNotificationEvent.OrderReturnRequested => KeyNotifySmsPaidOrder,
                AdminNotificationEvent.NewCustomer => KeyNotifySmsNewCustomer,
                AdminNotificationEvent.NewEmail => KeyNotifySmsNewEmail,
                _ => null
            };

            if (key is null) return false;
            var value = _settingService.GetByKey(key)?.Value;
            return bool.TryParse(value, out var on) && on;
        }

        private string[] GetNotificationEmails()
        {
            var raw = _settingService.GetByKey(KeyNotificationEmails)?.Value;
            if (string.IsNullOrWhiteSpace(raw))
                return Array.Empty<string>();

            return raw.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(e => e.Contains('@'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private string[] GetNotificationPhones()
        {
            var raw = _settingService.GetByKey(KeyNotificationPhones)?.Value;
            if (string.IsNullOrWhiteSpace(raw))
                return Array.Empty<string>();

            return raw.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(IsLikelyPhone)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private static bool IsLikelyPhone(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            return value.Count(char.IsDigit) >= 8;
        }

        public static string BuildSimpleHtml(string title, IEnumerable<(string Label, string Value)> rows)
        {
            var sb = new StringBuilder();
            sb.Append("""
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="border-collapse:collapse;">
                """);
            foreach (var (label, value) in rows)
            {
                sb.Append("""
                    <tr>
                      <td style="padding:10px 12px;border:1px solid #DBEAFE;background:#F0F9FF;width:34%;font-weight:600;color:#0F2B7C;vertical-align:top;">
                    """);
                sb.Append(WebUtility.HtmlEncode(label));
                sb.Append("""
                      </td>
                      <td style="padding:10px 12px;border:1px solid #DBEAFE;background:#FFFFFF;color:#334155;vertical-align:top;">
                    """);
                sb.Append(WebUtility.HtmlEncode(value ?? ""));
                sb.Append("</td></tr>");
            }
            sb.Append("</table>");
            return sb.ToString();
        }

        public static string BuildSimpleText(string title, IEnumerable<(string Label, string Value)> rows)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(title))
                sb.AppendLine(title.Trim());

            foreach (var (label, value) in rows)
            {
                sb.Append(label);
                sb.Append(": ");
                sb.AppendLine(value ?? "");
            }

            return sb.ToString().TrimEnd();
        }
    }
}
