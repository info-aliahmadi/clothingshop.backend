using Hydra.Infrastructure.Notification.Verification;
using Hydra.Infrastructure.Setting;
using Hydra.Infrastructure.Notification.Email.Interface;
using Hydra.Infrastructure.Notification.Email.Service;
using Hydra.Infrastructure.Notification.Email.Setting;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Service;
using Hydra.Infrastructure.Notification.Sms.Interface;
using Hydra.Infrastructure.Notification.Sms.Service;
using Hydra.Infrastructure.Notification.Sms.Setting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.Infrastructure.Notification
{
    public static class NotificationStartup
    {
        public static void AddNotificationConfig(this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddFeatureSetting<ISmtpSettingService, SmtpSettingService>();
            services.AddFeatureSetting<IImapSettingService, ImapSettingService>();
            services.AddFeatureSetting<ISmsSettingService, SmsSettingService>();

            services.AddSingleton<VerificationCooldown>();
            services.AddScoped<NotificationVerifier>();
            services.AddHttpClient<INotificationProbe, NotificationProbe>()
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

            services.AddTransient<IEmailService, EmailService>();
            services.AddTransient<ISmsService, SmsService>();

            services.AddScoped<INotificationActivityService, NullNotificationActivityService>();
            services.AddScoped<IAdminNotificationService, AdminNotificationService>();
            services.AddScoped<ICustomerNotificationService, CustomerNotificationService>();
        }
    }
}
