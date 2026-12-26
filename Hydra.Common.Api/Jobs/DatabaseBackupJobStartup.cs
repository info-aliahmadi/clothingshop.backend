using Hangfire;
using Hydra.Common.Core.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Hydra.Common.Api.Jobs
{
    /// <summary>
    /// Registers recurring database backup Hangfire jobs on application startup if enabled.
    /// </summary>
    public static class DatabaseBackupJobStartup
    {
        public static void UseDatabaseBackupJobs(this WebApplication app)
        {
            try
            {
                using var scope = app.Services.CreateScope();
                var backupService = scope.ServiceProvider.GetRequiredService<IDatabaseBackupService>();
                var schedule = backupService.GetScheduleAsync().GetAwaiter().GetResult()?.Data;

                if (schedule != null && schedule.IsEnabled)
                {
                    // "0 3 * * *" cron: Fires daily at 03:00 UTC during off-peak hours.
                    // The job method checks whether the configured interval (Daily, 3 days, 7 days, 30 days) is due.
                    RecurringJob.AddOrUpdate<IDatabaseBackupService>(
                        Services.DatabaseBackupService.BackupRecurringJobId,
                        service => service.ExecuteScheduledBackupAsync(CancellationToken.None),
                        "0 3 * * *");
                }
            }
            catch (Exception ex)
            {
                var logger = app.Services.GetService<ILoggerFactory>()?.CreateLogger("DatabaseBackupJobStartup");
                logger?.LogWarning(ex, "Could not initialize database backup recurring job on startup.");
            }
        }
    }
}
