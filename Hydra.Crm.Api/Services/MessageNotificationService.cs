using System.Net;
using System.Text.RegularExpressions;
using Hydra.Crm.Core.Domain.Message;
using Hydra.Crm.Core.Interfaces;
using Hydra.Crm.Core.Models.Message;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Kernel.Resources;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Hydra.Crm.Api.Services
{
    public class MessageNotificationService : IMessageNotificationService
    {
        private readonly IMessageSettingsService _messageSettingsService;
        private readonly IAdminNotificationService _adminNotificationService;
        private readonly IPushSubscriptionService _pushSubscriptionService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<MessageNotificationService> _logger;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;

        public MessageNotificationService(
            IMessageSettingsService messageSettingsService,
            IAdminNotificationService adminNotificationService,
            IPushSubscriptionService pushSubscriptionService,
            IConfiguration configuration,
            ILogger<MessageNotificationService> logger,
            IStringLocalizer<SharedResource> sharedlocalizer)
        {
            _messageSettingsService = messageSettingsService;
            _adminNotificationService = adminNotificationService;
            _pushSubscriptionService = pushSubscriptionService;
            _configuration = configuration;
            _logger = logger;
            _sharedlocalizer = sharedlocalizer;
        }

        public async Task NotifyMessageSentAsync(MessageModel message)
        {
            if (message == null || message.IsDraft) return;

            // Contact form, support requests, and private conversation replies
            if (message.MessageType is not (MessageType.Contact or MessageType.Request or MessageType.Private))
                return;

            var settings = _messageSettingsService.GetSettings().Data;
            if (settings == null) return;

            var preview = StripHtml(message.Content);
            if (preview.Length > 180) preview = preview[..180] + "…";

            var title = message.MessageType switch
            {
                MessageType.Contact => _sharedlocalizer["AdminEmailNewContactMessage"].Value,
                MessageType.Request => _sharedlocalizer["AdminEmailNewSupportMessage"].Value,
                _ => _sharedlocalizer["AdminEmailNewConversationReply"].Value,
            };

            var subject = string.IsNullOrWhiteSpace(message.Subject)
                ? title
                : _sharedlocalizer["AdminEmailNewMessageWithSubject", title, message.Subject].Value;

            try
            {
                var fromName = string.IsNullOrWhiteSpace(message.Name)
                    ? _sharedlocalizer["AdminLabelCustomer"].Value
                    : message.Name;
                var fromEmail = string.IsNullOrWhiteSpace(message.Email) ? "-" : message.Email;
                var typeLabel = message.MessageType switch
                {
                    MessageType.Contact => _sharedlocalizer["AdminMessageTypeContact"].Value,
                    MessageType.Request => _sharedlocalizer["AdminMessageTypeRequest"].Value,
                    MessageType.Private => _sharedlocalizer["AdminMessageTypePrivate"].Value,
                    _ => message.MessageType.ToString(),
                };
                await _adminNotificationService.NotifyAsync(AdminNotificationEvent.NewMessage, subject, [
                    (_sharedlocalizer["AdminLabelFrom"].Value, $"{fromName} ({fromEmail})"),
                    (_sharedlocalizer["AdminLabelType"].Value, typeLabel),
                    (_sharedlocalizer["AdminLabelSubject"].Value, message.Subject ?? ""),
                    (_sharedlocalizer["AdminLabelPreview"].Value, preview),
                ]);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send message notifications");
            }

            if (settings.EnablePushNotification &&
                message.ToUserIds is { Count: > 0 })
            {
                try
                {
                    var frontUrl = (_configuration["CoreOrigin:Url"] ?? "http://localhost:3000").TrimEnd('/');
                    var url = message.MessageType == MessageType.Private
                        ? $"{frontUrl}/dashboard/message/conversations"
                        : $"{frontUrl}/dashboard/message/inbox";

                    await _pushSubscriptionService.NotifyUsersAsync(
                        message.ToUserIds,
                        subject,
                        preview,
                        url);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send message push notifications");
                }
            }
        }

        private static string StripHtml(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;
            var text = Regex.Replace(html, "<[^>]+>", " ");
            text = WebUtility.HtmlDecode(text);
            return Regex.Replace(text, @"\s+", " ").Trim();
        }
    }
}
