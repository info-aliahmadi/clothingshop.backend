using System.Threading;
using System.Threading.Tasks;
using Hydra.Ai.Core.Models;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Ai.Core.Interfaces
{
    public interface IAiProductImageService
    {
        Task<Result<GenerateProductImagesResultModel>> GenerateProductImagesAsync(
            int userId,
            GenerateProductImagesRequest request,
            CancellationToken cancellationToken = default);
    }
}
