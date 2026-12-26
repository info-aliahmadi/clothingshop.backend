using Hydra.Crm.Core.Interfaces;
using Hydra.Crm.Core.Models;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Setting.Domain;
using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;

namespace Hydra.Crm.Api.Services
{
    public class MessageSettingsService : IMessageSettingsService
    {
        private readonly ISettingService _settingService;

        public MessageSettingsService(ISettingService settingService)
        {
            _settingService = settingService;
        }

        public Result<MessageSettingModel> GetSettings()
        {
            var result = new Result<MessageSettingModel>();
            var setting = new MessageSettingModel();

            var recipientIdsForContactMessageValue = _settingService.GetByKey(nameof(setting.RecipientIdsForContactMessage))?.Value;
            var recipientIdsForRequestMessage = _settingService.GetByKey(nameof(setting.RecipientIdsForRequestMessage))?.Value;
            var enableEmail = _settingService.GetByKey(nameof(setting.EnableEmailNotification))?.Value;
            var notifyPaidOrder = _settingService.GetByKey(nameof(setting.NotifyOnPaidOrder))?.Value;
            var notifyNewCustomer = _settingService.GetByKey(nameof(setting.NotifyOnNewCustomer))?.Value;
            var notifyNewEmail = _settingService.GetByKey(nameof(setting.NotifyOnNewEmail))?.Value;
            var notificationEmails = _settingService.GetByKey(nameof(setting.NotificationEmails))?.Value;
            var enableSms = _settingService.GetByKey(nameof(setting.EnableSmsNotification))?.Value;
            var notifySmsPaidOrder = _settingService.GetByKey(nameof(setting.NotifySmsOnPaidOrder))?.Value;
            var notifySmsNewCustomer = _settingService.GetByKey(nameof(setting.NotifySmsOnNewCustomer))?.Value;
            var notifySmsNewEmail = _settingService.GetByKey(nameof(setting.NotifySmsOnNewEmail))?.Value;
            var notificationPhones = _settingService.GetByKey(nameof(setting.NotificationPhones))?.Value;
            var enablePush = _settingService.GetByKey(nameof(setting.EnablePushNotification))?.Value;

            setting.RecipientIdsForContactMessage = !string.IsNullOrEmpty(recipientIdsForContactMessageValue)
                ? recipientIdsForContactMessageValue.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(int.Parse).ToArray()
                : Array.Empty<int>();

            setting.RecipientIdsForRequestMessage = !string.IsNullOrEmpty(recipientIdsForRequestMessage)
                ? recipientIdsForRequestMessage.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select(int.Parse).ToArray()
                : Array.Empty<int>();

            setting.EnableEmailNotification = bool.TryParse(enableEmail, out var emailOn) && emailOn;
            setting.NotifyOnPaidOrder = bool.TryParse(notifyPaidOrder, out var paidOn) && paidOn;
            setting.NotifyOnNewCustomer = bool.TryParse(notifyNewCustomer, out var customerOn) && customerOn;
            setting.NotifyOnNewEmail = bool.TryParse(notifyNewEmail, out var inboxOn) && inboxOn;
            setting.EnableSmsNotification = bool.TryParse(enableSms, out var smsOn) && smsOn;
            setting.NotifySmsOnPaidOrder = bool.TryParse(notifySmsPaidOrder, out var smsPaidOn) && smsPaidOn;
            setting.NotifySmsOnNewCustomer = bool.TryParse(notifySmsNewCustomer, out var smsCustomerOn) && smsCustomerOn;
            setting.NotifySmsOnNewEmail = bool.TryParse(notifySmsNewEmail, out var smsInboxOn) && smsInboxOn;
            setting.EnablePushNotification = bool.TryParse(enablePush, out var pushOn) && pushOn;
            setting.NotificationEmails = !string.IsNullOrEmpty(notificationEmails)
                ? notificationEmails.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(e => e.Contains('@'))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray()
                : Array.Empty<string>();
            setting.NotificationPhones = !string.IsNullOrEmpty(notificationPhones)
                ? notificationPhones.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(p => p.Count(char.IsDigit) >= 8)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray()
                : Array.Empty<string>();

            result.Data = setting;
            return result;
        }

        public Result<MessageSettingModel> AddOrUpdate(MessageSettingModel messageSettingModel)
        {
            var result = new Result<MessageSettingModel>();
            try
            {
                var emails = (messageSettingModel.NotificationEmails ?? Array.Empty<string>())
                    .Select(e => e.Trim())
                    .Where(e => !string.IsNullOrWhiteSpace(e) && e.Contains('@'))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                var phones = (messageSettingModel.NotificationPhones ?? Array.Empty<string>())
                    .Select(p => p.Trim())
                    .Where(p => !string.IsNullOrWhiteSpace(p) && p.Count(char.IsDigit) >= 8)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                messageSettingModel.NotificationEmails = emails;
                messageSettingModel.NotificationPhones = phones;
                messageSettingModel.RecipientIdsForContactMessage ??= Array.Empty<int>();
                messageSettingModel.RecipientIdsForRequestMessage ??= Array.Empty<int>();

                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.RecipientIdsForContactMessage),
                    Value = messageSettingModel.RecipientIdsForContactMessage.Length > 0
                        ? string.Join(",", messageSettingModel.RecipientIdsForContactMessage)
                        : null,
                    ValueType = SettingValueTypeEnum.IntegerArray
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.RecipientIdsForRequestMessage),
                    Value = messageSettingModel.RecipientIdsForRequestMessage.Length > 0
                        ? string.Join(",", messageSettingModel.RecipientIdsForRequestMessage)
                        : null,
                    ValueType = SettingValueTypeEnum.IntegerArray
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.EnableEmailNotification),
                    Value = messageSettingModel.EnableEmailNotification.ToString(),
                    ValueType = SettingValueTypeEnum.Boolean
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.NotifyOnPaidOrder),
                    Value = messageSettingModel.NotifyOnPaidOrder.ToString(),
                    ValueType = SettingValueTypeEnum.Boolean
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.NotifyOnNewCustomer),
                    Value = messageSettingModel.NotifyOnNewCustomer.ToString(),
                    ValueType = SettingValueTypeEnum.Boolean
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.NotifyOnNewEmail),
                    Value = messageSettingModel.NotifyOnNewEmail.ToString(),
                    ValueType = SettingValueTypeEnum.Boolean
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.NotificationEmails),
                    Value = emails.Length > 0 ? string.Join(",", emails) : null,
                    ValueType = SettingValueTypeEnum.stringArray
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.EnableSmsNotification),
                    Value = messageSettingModel.EnableSmsNotification.ToString(),
                    ValueType = SettingValueTypeEnum.Boolean
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.NotifySmsOnPaidOrder),
                    Value = messageSettingModel.NotifySmsOnPaidOrder.ToString(),
                    ValueType = SettingValueTypeEnum.Boolean
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.NotifySmsOnNewCustomer),
                    Value = messageSettingModel.NotifySmsOnNewCustomer.ToString(),
                    ValueType = SettingValueTypeEnum.Boolean
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.NotifySmsOnNewEmail),
                    Value = messageSettingModel.NotifySmsOnNewEmail.ToString(),
                    ValueType = SettingValueTypeEnum.Boolean
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.NotificationPhones),
                    Value = phones.Length > 0 ? string.Join(",", phones) : null,
                    ValueType = SettingValueTypeEnum.stringArray
                });
                _settingService.AddOrUpdate(new SiteSetting()
                {
                    Key = nameof(messageSettingModel.EnablePushNotification),
                    Value = messageSettingModel.EnablePushNotification.ToString(),
                    ValueType = SettingValueTypeEnum.Boolean
                });

                result.Data = messageSettingModel;
                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
    }
}
