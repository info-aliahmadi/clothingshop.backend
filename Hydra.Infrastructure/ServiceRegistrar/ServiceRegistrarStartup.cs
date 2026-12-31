using Hydra.Infrastructure.Setting;
using Hydra.Auth.Interface;
using Hydra.Auth.Service;
using Hydra.Infrastructure.Data;
using Hydra.Infrastructure.Scheduler.Service;
using Hydra.Kernel.Api;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Setting.Interface;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.Infrastructure.ServiceRegistrar
{
    public static class ServiceRegistrarStartup
    {
        public static void AddServices(this IServiceCollection services)
        {
            // services
            services.AddTransient<ICommandRepository, CommandRepository>();
            services.AddTransient<IQueryRepository, QueryRepository>();
            services.AddFeatureSetting<IShopSettingService, ShopSettingService>();
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IPermissionChecker, PermissionChecker>();
            services.AddSingleton<ISettingEncryptionService, SettingEncryptionService>();
            services.AddScoped<ISettingService, SettingService>();
            services.AddHostedService<SettingInitializer>();
            services.AddScoped<IScheduleService, ScheduleService>();
            services.AddScoped<IApiClient, ApiClient>();

        }
    }
}
