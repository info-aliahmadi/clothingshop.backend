using Hydra.Kernel.GeneralModels;
using Hydra.Socials.Core.Instagram.Models;

namespace Hydra.Socials.Core.Instagram.Interfaces
{
    public interface IInstagramConnectionService
    {
        Result<InstagramConnectionModel> GetConfigurationStatus();
        Task<Result<InstagramConnectionModel>> GetConnectionAsync();
        Task<Result<InstagramOAuthStartModel>> GetAuthorizationUrlAsync(int adminUserId);
        Task<Result<string>> HandleOAuthCallbackAsync(string code, string state);
        string BuildFrontendRedirect(string query);
        Task<Result> DisconnectAsync(int adminUserId);
    }
}
