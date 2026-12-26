using Hangfire;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramPublishRecurringRegistration : IHostedService
    {
        public const string PublishDueJobId = "socials-instagram-publish-due";
        public const string CommentSyncJobId = "socials-instagram-comment-sync";
        private readonly ILogger<InstagramPublishRecurringRegistration> _logger;

        public InstagramPublishRecurringRegistration(ILogger<InstagramPublishRecurringRegistration> logger)
        {
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                RecurringJob.AddOrUpdate<InstagramPublishJobs>(
                    PublishDueJobId,
                    x => x.ProcessDueJobs(),
                    Cron.Minutely);
                RecurringJob.AddOrUpdate<InstagramCommentJobs>(
                    CommentSyncJobId,
                    x => x.SyncDue(),
                    "*/5 * * * *"); // every 5 minutes
                _logger.LogInformation(
                    "Registered Hangfire jobs {PublishJob} and {CommentJob}",
                    PublishDueJobId,
                    CommentSyncJobId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not register Instagram Hangfire jobs (Hangfire may be unavailable).");
            }

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
