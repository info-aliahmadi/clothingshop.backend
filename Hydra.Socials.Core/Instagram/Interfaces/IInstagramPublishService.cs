using Hydra.Kernel.GeneralModels;
using Hydra.Socials.Core.Instagram.Models;

namespace Hydra.Socials.Core.Instagram.Interfaces
{
    public interface IInstagramPublishService
    {
        Task<Result<InstagramMediaJobModel>> CreateAsync(int adminUserId, InstagramCreatePublishModel model);
        Task<Result<List<InstagramMediaJobModel>>> GetJobsAsync(string? statusFilter = null);
        Task<Result<InstagramMediaJobModel>> GetJobByIdAsync(int jobId);
        Task<Result> CancelAsync(int jobId);
        Task<Result<InstagramMediaJobModel>> RescheduleAsync(InstagramRescheduleModel model);
        Task<Result<List<InstagramRemoteMediaModel>>> GetRemoteMediaAsync(int limit = 25);

        /// <summary>Storefront: latest public posts when IG is connected; empty list otherwise.</summary>
        Task<Result<InstagramPublicFeedModel>> GetPublicFeedAsync(int limit = 4);

        /// <summary>Hangfire entry: publish one job.</summary>
        Task PublishJobAsync(int jobId);

        /// <summary>Hangfire entry: pick due scheduled jobs.</summary>
        Task ProcessDueJobsAsync();
    }
}
