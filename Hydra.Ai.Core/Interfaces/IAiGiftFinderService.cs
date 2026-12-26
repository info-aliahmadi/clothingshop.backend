using Hydra.Ai.Core.Models;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Ai.Core.Interfaces
{
    public interface IAiGiftFinderService
    {
        /// <summary>
        /// Analyzes a gift shopping query, searches the catalog for matching in-stock products,
        /// and returns reasoned recommendations.
        /// </summary>
        Task<Result<GiftFinderResponse>> FindGiftsAsync(GiftFinderRequest request, CancellationToken cancellationToken = default);
    }
}
