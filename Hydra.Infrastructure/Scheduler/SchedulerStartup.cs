using Hangfire;
using Hangfire.Dashboard;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Hydra.Infrastructure.Scheduler
{
    public static class Scheduler
    {
        /// <summary>
        /// Registers Hangfire with PostgreSQL storage and a background server.
        /// </summary>
        public static void AddScheduler(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? configuration["ConnectionStrings:DefaultConnection"];

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Hangfire requires ConnectionStrings:DefaultConnection.");
            }

            services.AddHangfire(config => config
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UsePostgreSqlStorage(options =>
                {
                    options.UseNpgsqlConnection(connectionString);
                }));

            services.AddHangfireServer(options =>
            {
                options.WorkerCount = Math.Max(1, Environment.ProcessorCount / 2);
                options.Queues = new[] { "default" };
            });
        }

        /// <summary>
        /// Maps the Hangfire dashboard (Development: open; Production: local requests only).
        /// </summary>
        public static void UseScheduler(this WebApplication app)
        {
            var dashboardOptions = new DashboardOptions
            {
                Authorization = app.Environment.IsDevelopment()
                    ? new IDashboardAuthorizationFilter[] { new HangfireAllowAllAuthorizationFilter() }
                    : new IDashboardAuthorizationFilter[] { new LocalRequestsOnlyAuthorizationFilter() }
            };

            app.UseHangfireDashboard("/hangfire", dashboardOptions);
        }
    }

    /// <summary>
    /// Development-only: allow Hangfire dashboard without extra auth.
    /// </summary>
    internal sealed class HangfireAllowAllAuthorizationFilter : IDashboardAuthorizationFilter
    {
        public bool Authorize(DashboardContext context) => true;
    }
}
