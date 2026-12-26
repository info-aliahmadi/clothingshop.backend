using Hydra.Kernel.GeneralModels;
using Hydra.Socials.Core.Instagram.Models;

namespace Hydra.Socials.Core.Instagram.Interfaces
{
    public interface IInstagramInsightsService
    {
        Task<Result<InstagramInsightsDashboardModel>> GetDashboardAsync(int mediaLimit = 12);
    }
}
