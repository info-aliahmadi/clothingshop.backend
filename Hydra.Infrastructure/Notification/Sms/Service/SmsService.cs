using Hydra.Infrastructure.Notification.Sms.Interface;
using Hydra.Infrastructure.Notification.Sms.Models;
using Hydra.Infrastructure.Notification.Sms.Setting;
using Twilio.Clients;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace Hydra.Infrastructure.Notification.Sms.Service
{
    public class SmsService : ISmsService
    {
        private readonly ISmsSettingService _smsSetting;

        public SmsService(ISmsSettingService smsSetting)
        {
            _smsSetting = smsSetting;
        }

        public bool IsEnabled()
        {
            return _smsSetting.Current.IsEnabled;
        }

        public List<SmsMessage> ReceiveSms()
        {
            throw new NotImplementedException();
        }

        public void Send(SmsMessage smsMessage)
        {
            var options = _smsSetting.Current;
            if (!options.IsEnabled) return;
            // Avoid sharing mutable credentials across concurrent deliveries.
            var client = new TwilioRestClient(options.AccountSid, options.AuthToken);
            foreach (var number in smsMessage.ToNumbers)
            {
                MessageResource.Create(
                    body: smsMessage.Text,
                    from: new PhoneNumber(options.FromNumber),
                    to: new PhoneNumber(number), client: client
                );
            }
        }
    }
}
