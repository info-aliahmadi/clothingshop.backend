using System.Net;
using System.Text;
using Hydra.Infrastructure.Notification.Email.Interface;
using Hydra.Infrastructure.Notification.Email.Models;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Infrastructure.Notification.Sms.Interface;
using Hydra.Infrastructure.Notification.Sms.Models;
using Hydra.Kernel.Resources;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Hydra.Infrastructure.Notification.Service
{
    public class CustomerNotificationService : ICustomerNotificationService
    {
        private const int MaxNoteLength = 120;

        private readonly IEmailService _emailService;
        private readonly ISmsService _smsService;
        private readonly INotificationActivityService _activityService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<CustomerNotificationService> _logger;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;

        public CustomerNotificationService(
            IEmailService emailService,
            ISmsService smsService,
            INotificationActivityService activityService,
            IConfiguration configuration,
            ILogger<CustomerNotificationService> logger,
            IStringLocalizer<SharedResource> sharedlocalizer)
        {
            _emailService = emailService;
            _smsService = smsService;
            _activityService = activityService;
            _configuration = configuration;
            _logger = logger;
            _sharedlocalizer = sharedlocalizer;
        }

        public async Task NotifyAsync(CustomerNotificationEvent eventType, CustomerNotificationPayload payload)
        {
            if (payload is null)
                return;

            var name = ResolveCustomerName(payload.CustomerName);
            var emailSent = false;
            var smsSent = false;

            try
            {
                emailSent = SendEmail(eventType, payload, name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send customer email notification for {EventType}", eventType);
            }

            try
            {
                smsSent = SendSms(eventType, payload, name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send customer SMS notification for {EventType}", eventType);
            }

            var (title, message) = BuildActivityCopy(eventType, payload, name);
            await _activityService.LogAsync(new NotificationActivityLog
            {
                Audience = NotificationActivityLog.AudienceCustomer,
                EventType = eventType.ToString(),
                Title = title,
                Message = message,
                UserId = payload.UserId,
                ActorUserId = payload.ActorUserId,
                RelatedEntityType = payload.RelatedEntityType,
                RelatedEntityId = payload.RelatedEntityId,
                EmailSent = emailSent,
                SmsSent = smsSent,
            });
        }

        private (string Title, string Message) BuildActivityCopy(
            CustomerNotificationEvent eventType,
            CustomerNotificationPayload payload,
            string name)
        {
            return eventType switch
            {
                CustomerNotificationEvent.Welcome => (
                    _sharedlocalizer["CustomerEmailWelcomeSubject"].Value,
                    _sharedlocalizer["CustomerSmsWelcome", name, _sharedlocalizer["InvoiceBrandName"].Value].Value),

                CustomerNotificationEvent.OrderPaid => (
                    _sharedlocalizer["CustomerEmailOrderPaidSubject", payload.OrderId].Value,
                    _sharedlocalizer["CustomerSmsOrderPaid", name, payload.OrderId, payload.FinalPrice.ToString("N0")].Value),

                CustomerNotificationEvent.OrderNote => (
                    _sharedlocalizer["CustomerEmailOrderNoteSubject", payload.OrderId].Value,
                    _sharedlocalizer["CustomerSmsOrderNote", name, payload.OrderId, TruncateNote(payload.Note ?? "")].Value),

                CustomerNotificationEvent.OrderShipped => (
                    _sharedlocalizer["CustomerEmailOrderShippedSubject", payload.OrderId].Value,
                    _sharedlocalizer["CustomerSmsOrderShipped", name, payload.OrderId, payload.TrackingNumber ?? ""].Value),

                CustomerNotificationEvent.PasswordChanged => (
                    _sharedlocalizer["CustomerEmailPasswordChangedSubject"].Value,
                    _sharedlocalizer["CustomerSmsPasswordChanged", name].Value),

                CustomerNotificationEvent.AddressAdded => (
                    _sharedlocalizer["CustomerEmailAddressAddedSubject"].Value,
                    _sharedlocalizer["CustomerSmsAddressAdded", name].Value),

                CustomerNotificationEvent.AddressUpdated => (
                    _sharedlocalizer["CustomerEmailAddressUpdatedSubject"].Value,
                    _sharedlocalizer["CustomerSmsAddressUpdated", name].Value),

                CustomerNotificationEvent.ReviewAdded => (
                    _sharedlocalizer["CustomerEmailReviewAddedSubject"].Value,
                    _sharedlocalizer["CustomerSmsReviewAdded", name, payload.ProductName ?? ""].Value),

                CustomerNotificationEvent.ReviewReplied => (
                    _sharedlocalizer["CustomerEmailReviewRepliedSubject"].Value,
                    _sharedlocalizer["CustomerSmsReviewReplied", name, payload.ProductName ?? "", TruncateNote(payload.ReplyText ?? payload.Note ?? "")].Value),

                CustomerNotificationEvent.GiftCardPurchased => (
                    _sharedlocalizer["CustomerEmailGiftCardPurchasedSubject"].Value,
                    _sharedlocalizer["CustomerSmsGiftCardPurchased", name, payload.FinalPrice.ToString("N0")].Value),

                CustomerNotificationEvent.GiftCardReceived => (
                    _sharedlocalizer["CustomerEmailGiftCardReceivedSubject"].Value,
                    _sharedlocalizer["CustomerSmsGiftCardReceived", name, payload.FinalPrice.ToString("N0")].Value),

                CustomerNotificationEvent.GiftCardRedeemed => (
                    _sharedlocalizer["CustomerEmailGiftCardRedeemedSubject"].Value,
                    _sharedlocalizer["CustomerSmsGiftCardRedeemed", name, payload.ActorDisplayName ?? "", payload.FinalPrice.ToString("N0")].Value),

                CustomerNotificationEvent.CreditTopUpPaid => (
                    _sharedlocalizer["CustomerEmailCreditTopUpPaidSubject"].Value,
                    _sharedlocalizer["CustomerSmsCreditTopUpPaid", name, payload.FinalPrice.ToString("N0")].Value),

                CustomerNotificationEvent.OrderReturnRequested => (
                    _sharedlocalizer["CustomerEmailOrderReturnRequestedSubject", payload.OrderId].Value,
                    _sharedlocalizer["CustomerSmsOrderReturnRequested", name, payload.OrderId, payload.FinalPrice.ToString("N0")].Value),

                CustomerNotificationEvent.OrderReturnApproved => (
                    _sharedlocalizer["CustomerEmailOrderReturnApprovedSubject", payload.OrderId].Value,
                    _sharedlocalizer["CustomerSmsOrderReturnApproved", name, payload.OrderId, payload.FinalPrice.ToString("N0")].Value),

                CustomerNotificationEvent.OrderReturnRejected => (
                    _sharedlocalizer["CustomerEmailOrderReturnRejectedSubject", payload.OrderId].Value,
                    _sharedlocalizer["CustomerSmsOrderReturnRejected", name, payload.OrderId].Value),

                CustomerNotificationEvent.AbandonedCart => (
                    _sharedlocalizer["CustomerEmailAbandonedCartSubject"].Value,
                    _sharedlocalizer["CustomerSmsAbandonedCart", name, payload.CartItemCount].Value),

                _ => (eventType.ToString(), eventType.ToString())
            };
        }

        private bool SendEmail(CustomerNotificationEvent eventType, CustomerNotificationPayload payload, string name)
        {
            if (!_emailService.IsEnabled() || !IsLikelyEmail(payload.ToEmail))
                return false;

            var frontUrl = (_configuration["CoreOrigin:Url"] ?? "https://kidytoy.ir").TrimEnd('/');

            switch (eventType)
            {
                case CustomerNotificationEvent.Welcome:
                {
                    var brand = $"<strong>{WebUtility.HtmlEncode(_sharedlocalizer["InvoiceBrandName"])}</strong>";
                    var subject = _sharedlocalizer["CustomerEmailWelcomeSubject"].Value;
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailWelcomeBody1", brand]}</p>
                        <p style="margin:0 0 18px;">{_sharedlocalizer["CustomerEmailWelcomeBody2"]}</p>
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}" style="display:inline-block;padding:12px 22px;background:#2563EB;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailWelcomeCta"]}
                          </a>
                        </p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.OrderPaid:
                {
                    var subject = _sharedlocalizer["CustomerEmailOrderPaidSubject", payload.OrderId].Value;
                    var sb = new StringBuilder();
                    sb.Append($"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailOrderPaidBody", payload.OrderId]}</p>
                        """);
                    sb.Append($"""
                        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="border-collapse:collapse;margin:0 0 16px;">
                          <tr>
                            <td style="padding:10px 12px;border:1px solid #DBEAFE;background:#F0F9FF;font-weight:600;color:#0F2B7C;">{_sharedlocalizer["InvoiceProduct"]}</td>
                            <td style="padding:10px 12px;border:1px solid #DBEAFE;background:#F0F9FF;font-weight:600;color:#0F2B7C;text-align:center;">{_sharedlocalizer["InvoiceQuantity"]}</td>
                            <td style="padding:10px 12px;border:1px solid #DBEAFE;background:#F0F9FF;font-weight:600;color:#0F2B7C;text-align:left;">{_sharedlocalizer["CustomerEmailOrderPaidAmountHeader"]}</td>
                          </tr>
                        """);
                    foreach (var item in payload.Items ?? [])
                    {
                        sb.Append("<tr>");
                        sb.Append("""<td style="padding:10px 12px;border:1px solid #DBEAFE;color:#334155;">""")
                            .Append(WebUtility.HtmlEncode(item.ProductName))
                            .Append("</td>");
                        sb.Append("""<td style="padding:10px 12px;border:1px solid #DBEAFE;color:#334155;text-align:center;">""")
                            .Append(item.Quantity)
                            .Append("</td>");
                        sb.Append("""<td style="padding:10px 12px;border:1px solid #DBEAFE;color:#334155;text-align:left;direction:ltr;">""")
                            .Append(item.LineTotal.ToString("N0"))
                            .Append("</td>");
                        sb.Append("</tr>");
                    }
                    sb.Append("</table>");
                    sb.Append($"""
                        <p style="margin:0 0 18px;font-size:16px;color:#0F2B7C;"><strong>{_sharedlocalizer["CustomerEmailOrderPaidAmountLabel"]}</strong> <span style="direction:ltr;display:inline-block;">{payload.FinalPrice.ToString("N0")}</span></p>
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/profile?tab=orders" style="display:inline-block;padding:12px 22px;background:#00A99D;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailOrderPaidCta"]}
                          </a>
                        </p>
                        """);
                    SendEmailMessage(payload.ToEmail!, name, subject, sb.ToString());
                    return true;
                }
                case CustomerNotificationEvent.OrderNote:
                {
                    if (string.IsNullOrWhiteSpace(payload.Note))
                        return false;
                    var subject = _sharedlocalizer["CustomerEmailOrderNoteSubject", payload.OrderId].Value;
                    var safeNote = WebUtility.HtmlEncode(payload.Note.Trim()).Replace("\n", "<br/>");
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailOrderNoteBody", payload.OrderId]}</p>
                        <div style="margin:0 0 18px;padding:14px 16px;border:1px solid #DBEAFE;background:#F0F9FF;border-radius:10px;color:#334155;line-height:1.7;">
                          {safeNote}
                        </div>
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/profile?tab=orders" style="display:inline-block;padding:12px 22px;background:#00A99D;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailOrderNoteCta"]}
                          </a>
                        </p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.OrderShipped:
                {
                    if (string.IsNullOrWhiteSpace(payload.TrackingNumber))
                        return false;
                    var subject = _sharedlocalizer["CustomerEmailOrderShippedSubject", payload.OrderId].Value;
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailOrderShippedBody", payload.OrderId]}</p>
                        <p style="margin:0 0 18px;"><strong>{_sharedlocalizer["CustomerEmailOrderShippedTrackingLabel"]}</strong> <span style="direction:ltr;display:inline-block;">{WebUtility.HtmlEncode(payload.TrackingNumber)}</span></p>
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/profile?tab=orders" style="display:inline-block;padding:12px 22px;background:#00A99D;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailOrderShippedCta"]}
                          </a>
                        </p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.PasswordChanged:
                {
                    var subject = _sharedlocalizer["CustomerEmailPasswordChangedSubject"].Value;
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 18px;">{_sharedlocalizer["CustomerEmailPasswordChangedBody"]}</p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.AddressAdded:
                {
                    var subject = _sharedlocalizer["CustomerEmailAddressAddedSubject"].Value;
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 18px;">{_sharedlocalizer["CustomerEmailAddressAddedBody"]}</p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.AddressUpdated:
                {
                    var subject = _sharedlocalizer["CustomerEmailAddressUpdatedSubject"].Value;
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 18px;">{_sharedlocalizer["CustomerEmailAddressUpdatedBody"]}</p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.ReviewAdded:
                {
                    var product = WebUtility.HtmlEncode(payload.ProductName ?? "");
                    var subject = _sharedlocalizer["CustomerEmailReviewAddedSubject"].Value;
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 18px;">{_sharedlocalizer["CustomerEmailReviewAddedBody", product]}</p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.ReviewReplied:
                {
                    var reply = payload.ReplyText ?? payload.Note;
                    if (string.IsNullOrWhiteSpace(reply))
                        return false;
                    var product = WebUtility.HtmlEncode(payload.ProductName ?? "");
                    var safeReply = WebUtility.HtmlEncode(reply.Trim()).Replace("\n", "<br/>");
                    var subject = _sharedlocalizer["CustomerEmailReviewRepliedSubject"].Value;
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailReviewRepliedBody", product]}</p>
                        <div style="margin:0 0 18px;padding:14px 16px;border:1px solid #DBEAFE;background:#F0F9FF;border-radius:10px;color:#334155;line-height:1.7;">
                          {safeReply}
                        </div>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.GiftCardPurchased:
                {
                    var subject = _sharedlocalizer["CustomerEmailGiftCardPurchasedSubject"].Value;
                    var code = WebUtility.HtmlEncode(payload.GiftCardCode ?? "");
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGiftCardPurchasedBody", payload.FinalPrice.ToString("N0")]}</p>
                        <p style="margin:0 0 18px;"><strong>{_sharedlocalizer["CustomerEmailGiftCardCodeLabel"]}</strong> <span style="direction:ltr;display:inline-block;font-family:monospace;">{code}</span></p>
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/profile?tab=giftCards" style="display:inline-block;padding:12px 22px;background:#00A99D;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailGiftCardPurchasedCta"]}
                          </a>
                        </p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.GiftCardReceived:
                {
                    var subject = _sharedlocalizer["CustomerEmailGiftCardReceivedSubject"].Value;
                    var code = WebUtility.HtmlEncode(payload.GiftCardCode ?? "");
                    var fromName = WebUtility.HtmlEncode(payload.ActorDisplayName ?? _sharedlocalizer["InvoiceBrandName"].Value);
                    var sb = new StringBuilder();
                    sb.Append($"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGiftCardReceivedBody", fromName, payload.FinalPrice.ToString("N0")]}</p>
                        """);
                    if (!string.IsNullOrWhiteSpace(payload.RecipientMessage))
                    {
                        var safeMsg = WebUtility.HtmlEncode(payload.RecipientMessage.Trim()).Replace("\n", "<br/>");
                        sb.Append($"""
                            <div style="margin:0 0 18px;padding:14px 16px;border:1px solid #DBEAFE;background:#F0F9FF;border-radius:10px;color:#334155;line-height:1.7;">
                              {safeMsg}
                            </div>
                            """);
                    }
                    sb.Append($"""
                        <p style="margin:0 0 18px;"><strong>{_sharedlocalizer["CustomerEmailGiftCardCodeLabel"]}</strong> <span style="direction:ltr;display:inline-block;font-family:monospace;">{code}</span></p>
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/gift-cards" style="display:inline-block;padding:12px 22px;background:#7C3AED;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailGiftCardReceivedCta"]}
                          </a>
                        </p>
                        """);
                    SendEmailMessage(payload.ToEmail!, name, subject, sb.ToString());
                    return true;
                }
                case CustomerNotificationEvent.GiftCardRedeemed:
                {
                    var subject = _sharedlocalizer["CustomerEmailGiftCardRedeemedSubject"].Value;
                    var redeemer = WebUtility.HtmlEncode(payload.ActorDisplayName ?? "");
                    var code = WebUtility.HtmlEncode(payload.GiftCardCode ?? "");
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGiftCardRedeemedBody", redeemer, payload.FinalPrice.ToString("N0")]}</p>
                        <p style="margin:0 0 18px;"><strong>{_sharedlocalizer["CustomerEmailGiftCardCodeLabel"]}</strong> <span style="direction:ltr;display:inline-block;font-family:monospace;">{code}</span></p>
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/profile?tab=giftCards" style="display:inline-block;padding:12px 22px;background:#00A99D;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailGiftCardPurchasedCta"]}
                          </a>
                        </p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.CreditTopUpPaid:
                {
                    var subject = _sharedlocalizer["CustomerEmailCreditTopUpPaidSubject"].Value;
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailCreditTopUpPaidBody", payload.FinalPrice.ToString("N0")]}</p>
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/profile?tab=wallet" style="display:inline-block;padding:12px 22px;background:#00A99D;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailCreditTopUpPaidCta"]}
                          </a>
                        </p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.OrderReturnRequested:
                {
                    var subject = _sharedlocalizer["CustomerEmailOrderReturnRequestedSubject", payload.OrderId].Value;
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailOrderReturnRequestedBody", payload.OrderId, payload.FinalPrice.ToString("N0")]}</p>
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/profile?tab=orders" style="display:inline-block;padding:12px 22px;background:#00A99D;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailOrderReturnCta"]}
                          </a>
                        </p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                case CustomerNotificationEvent.OrderReturnApproved:
                {
                    var subject = _sharedlocalizer["CustomerEmailOrderReturnApprovedSubject", payload.OrderId].Value;
                    var sb = new StringBuilder();
                    sb.Append($"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailOrderReturnApprovedBody", payload.OrderId, payload.FinalPrice.ToString("N0")]}</p>
                        """);
                    if (!string.IsNullOrWhiteSpace(payload.Note))
                    {
                        var safeNote = WebUtility.HtmlEncode(payload.Note.Trim()).Replace("\n", "<br/>");
                        sb.Append($"""
                            <div style="margin:0 0 18px;padding:14px 16px;border:1px solid #DBEAFE;background:#F0F9FF;border-radius:10px;color:#334155;line-height:1.7;">
                              {safeNote}
                            </div>
                            """);
                    }
                    sb.Append($"""
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/profile?tab=wallet" style="display:inline-block;padding:12px 22px;background:#00A99D;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailCreditTopUpPaidCta"]}
                          </a>
                        </p>
                        """);
                    SendEmailMessage(payload.ToEmail!, name, subject, sb.ToString());
                    return true;
                }
                case CustomerNotificationEvent.OrderReturnRejected:
                {
                    var subject = _sharedlocalizer["CustomerEmailOrderReturnRejectedSubject", payload.OrderId].Value;
                    var sb = new StringBuilder();
                    sb.Append($"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailOrderReturnRejectedBody", payload.OrderId]}</p>
                        """);
                    if (!string.IsNullOrWhiteSpace(payload.Note))
                    {
                        var safeNote = WebUtility.HtmlEncode(payload.Note.Trim()).Replace("\n", "<br/>");
                        sb.Append($"""
                            <div style="margin:0 0 18px;padding:14px 16px;border:1px solid #DBEAFE;background:#F0F9FF;border-radius:10px;color:#334155;line-height:1.7;">
                              {safeNote}
                            </div>
                            """);
                    }
                    sb.Append($"""
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/profile?tab=orders" style="display:inline-block;padding:12px 22px;background:#00A99D;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailOrderReturnCta"]}
                          </a>
                        </p>
                        """);
                    SendEmailMessage(payload.ToEmail!, name, subject, sb.ToString());
                    return true;
                }
                case CustomerNotificationEvent.AbandonedCart:
                {
                    var subject = _sharedlocalizer["CustomerEmailAbandonedCartSubject"].Value;
                    var body = $"""
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailGreeting", WebUtility.HtmlEncode(name)]}</p>
                        <p style="margin:0 0 14px;">{_sharedlocalizer["CustomerEmailAbandonedCartBody", payload.CartItemCount]}</p>
                        <p style="margin:0 0 24px;">
                          <a href="{frontUrl}/checkout" style="display:inline-block;padding:12px 22px;background:#00A99D;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                            {_sharedlocalizer["CustomerEmailAbandonedCartCta"]}
                          </a>
                        </p>
                        """;
                    SendEmailMessage(payload.ToEmail!, name, subject, body);
                    return true;
                }
                default:
                    return false;
            }
        }

        private bool SendSms(CustomerNotificationEvent eventType, CustomerNotificationPayload payload, string name)
        {
            if (!_smsService.IsEnabled() || !IsLikelyPhone(payload.ToPhone))
                return false;

            string? text = eventType switch
            {
                CustomerNotificationEvent.Welcome =>
                    _sharedlocalizer["CustomerSmsWelcome", name, _sharedlocalizer["InvoiceBrandName"].Value].Value,

                CustomerNotificationEvent.OrderPaid =>
                    _sharedlocalizer["CustomerSmsOrderPaid", name, payload.OrderId, payload.FinalPrice.ToString("N0")].Value,

                CustomerNotificationEvent.OrderNote when !string.IsNullOrWhiteSpace(payload.Note) =>
                    _sharedlocalizer["CustomerSmsOrderNote", name, payload.OrderId, TruncateNote(payload.Note.Trim())].Value,

                CustomerNotificationEvent.OrderShipped when !string.IsNullOrWhiteSpace(payload.TrackingNumber) =>
                    _sharedlocalizer["CustomerSmsOrderShipped", name, payload.OrderId, payload.TrackingNumber].Value,

                CustomerNotificationEvent.PasswordChanged =>
                    _sharedlocalizer["CustomerSmsPasswordChanged", name].Value,

                CustomerNotificationEvent.AddressAdded =>
                    _sharedlocalizer["CustomerSmsAddressAdded", name].Value,

                CustomerNotificationEvent.AddressUpdated =>
                    _sharedlocalizer["CustomerSmsAddressUpdated", name].Value,

                CustomerNotificationEvent.ReviewAdded =>
                    _sharedlocalizer["CustomerSmsReviewAdded", name, payload.ProductName ?? ""].Value,

                CustomerNotificationEvent.ReviewReplied when !string.IsNullOrWhiteSpace(payload.ReplyText ?? payload.Note) =>
                    _sharedlocalizer["CustomerSmsReviewReplied", name, payload.ProductName ?? "", TruncateNote((payload.ReplyText ?? payload.Note)!.Trim())].Value,

                CustomerNotificationEvent.GiftCardPurchased =>
                    _sharedlocalizer["CustomerSmsGiftCardPurchased", name, payload.FinalPrice.ToString("N0")].Value,

                CustomerNotificationEvent.GiftCardReceived =>
                    _sharedlocalizer["CustomerSmsGiftCardReceived", name, payload.FinalPrice.ToString("N0")].Value,

                CustomerNotificationEvent.GiftCardRedeemed =>
                    _sharedlocalizer["CustomerSmsGiftCardRedeemed", name, payload.ActorDisplayName ?? "", payload.FinalPrice.ToString("N0")].Value,

                CustomerNotificationEvent.CreditTopUpPaid =>
                    _sharedlocalizer["CustomerSmsCreditTopUpPaid", name, payload.FinalPrice.ToString("N0")].Value,

                CustomerNotificationEvent.OrderReturnRequested =>
                    _sharedlocalizer["CustomerSmsOrderReturnRequested", name, payload.OrderId, payload.FinalPrice.ToString("N0")].Value,

                CustomerNotificationEvent.OrderReturnApproved =>
                    _sharedlocalizer["CustomerSmsOrderReturnApproved", name, payload.OrderId, payload.FinalPrice.ToString("N0")].Value,

                CustomerNotificationEvent.OrderReturnRejected =>
                    _sharedlocalizer["CustomerSmsOrderReturnRejected", name, payload.OrderId].Value,

                CustomerNotificationEvent.AbandonedCart =>
                    _sharedlocalizer["CustomerSmsAbandonedCart", name, payload.CartItemCount].Value,

                _ => null
            };

            if (string.IsNullOrWhiteSpace(text))
                return false;

            SendSmsMessage(payload.ToPhone!, text);
            return true;
        }

        private string ResolveCustomerName(string? customerName)
        {
            return string.IsNullOrWhiteSpace(customerName)
                ? _sharedlocalizer["CustomerEmailDefaultName"].Value
                : customerName.Trim();
        }

        private static string TruncateNote(string note)
        {
            if (string.IsNullOrEmpty(note)) return string.Empty;
            if (note.Length <= MaxNoteLength)
                return note;
            return note[..MaxNoteLength] + "…";
        }

        private static bool IsLikelyEmail(string? value)
            => !string.IsNullOrWhiteSpace(value) && value.Contains('@');

        private static bool IsLikelyPhone(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            return value.Count(char.IsDigit) >= 8;
        }

        private void SendEmailMessage(string toEmail, string toName, string subject, string htmlBody)
        {
            var message = new EmailMessage
            {
                Subject = subject,
                Content = htmlBody,
            };
            message.ToAddresses.Add(new EmailAddress
            {
                Address = toEmail,
                Name = toName,
            });
            _emailService.Send(message);
        }

        private void SendSmsMessage(string toPhone, string text)
        {
            var message = new SmsMessage { Text = text.Trim() };
            message.ToNumbers.Add(toPhone.Trim());
            _smsService.Send(message);
        }
    }
}
