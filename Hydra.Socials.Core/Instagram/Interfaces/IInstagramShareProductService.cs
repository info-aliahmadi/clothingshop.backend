using Hydra.Kernel.GeneralModels;
using Hydra.Socials.Core.Instagram.Models;

namespace Hydra.Socials.Core.Instagram.Interfaces
{
    public interface IInstagramShareProductService
    {
        Task<Result<InstagramProductShareDraftModel>> GetDraftAsync(int productId);
        Task<Result<InstagramMediaJobModel>> ShareAsync(int adminUserId, InstagramShareProductModel model);
    }
}
