using Hydra.Common.Api.Handler;
using Hydra.Common.Api.Services;
using Hydra.Common.Core.Constants;
using Hydra.Common.Core.Interfaces;
using Hydra.Infrastructure.ModuleExtension;
using Hydra.Infrastructure.Security.Extension;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.Common.Api.Endpoints
{
    /// <summary>
    /// Module registration for application, database backup, and console log setting endpoints.
    /// </summary>
    public class SettingModule : IModule
    {
        private const string API_SCHEMA = "/Setting";

        public IServiceCollection RegisterModules(IServiceCollection services, IConfiguration configuration)
        {
            services.AddScoped<IDatabaseBackupService, DatabaseBackupService>();
            return services;
        }

        public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet(API_SCHEMA + "/GetBackups", DatabaseBackupHandler.GetBackups)
                .RequirePermission(SettingPermissionTypes.SETTING_DATABASE_BACKUP_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/CreateBackup", DatabaseBackupHandler.CreateBackup)
                .RequirePermission(SettingPermissionTypes.SETTING_DATABASE_BACKUP_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/DeleteBackup", DatabaseBackupHandler.DeleteBackup)
                .RequirePermission(SettingPermissionTypes.SETTING_DATABASE_BACKUP_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/DownloadBackup", DatabaseBackupHandler.DownloadBackup)
                .RequirePermission(SettingPermissionTypes.SETTING_DATABASE_BACKUP_MANAGEMENT);
            endpoints.MapGet(API_SCHEMA + "/GetBackupSchedule", DatabaseBackupHandler.GetSchedule)
                .RequirePermission(SettingPermissionTypes.SETTING_DATABASE_BACKUP_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/UpdateBackupSchedule", DatabaseBackupHandler.UpdateSchedule)
                .RequirePermission(SettingPermissionTypes.SETTING_DATABASE_BACKUP_MANAGEMENT);

            endpoints.MapGet(API_SCHEMA + "/GetConsoleLogs", ConsoleLogHandler.GetConsoleLogs)
                .RequirePermission(SettingPermissionTypes.SETTING_LOGS_MANAGEMENT);
            endpoints.MapPost(API_SCHEMA + "/ClearConsoleLogs", ConsoleLogHandler.ClearConsoleLogs)
                .RequirePermission(SettingPermissionTypes.SETTING_LOGS_MANAGEMENT);

            return endpoints;
        }
    }
}
