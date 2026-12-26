using Hydra.Kernel.GeneralModels;
using Hydra.Search.Api.Models;

namespace Hydra.Search.Api.Interfaces
{
    public interface IGlobalSearchService
    {
        Task<Result<GlobalSearchResponse>> SearchAsync(int userId, string query, int takePerType);
    }
}
