using Hydra.Socials.Core.Instagram.Interfaces;

namespace Hydra.Socials.Api.Instagram.Services
{
    /// <summary>
    /// Hangfire-friendly entry points (must be public instance methods).
    /// </summary>
    public class InstagramPublishJobs
    {
        private readonly IInstagramPublishService _publishService;

        public InstagramPublishJobs(IInstagramPublishService publishService)
        {
            _publishService = publishService;
        }

        public Task PublishJob(int jobId) => _publishService.PublishJobAsync(jobId);

        public Task ProcessDueJobs() => _publishService.ProcessDueJobsAsync();
    }
}
