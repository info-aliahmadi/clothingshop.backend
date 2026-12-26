using Hydra.Kernel.GeneralModels;
using Hydra.Common.Core.Models;

namespace Hydra.Common.Core.Interfaces
{
    public interface ISearchTermService
    {
        Task<Result<PaginatedList<SearchTermModel>>> GetList(GridDataBound dataGrid);

        Task<Result<SearchTermModel>> GetById(int id);

        Task<Result<SearchTermModel>> Add(SearchTermModel searchTermModel);

        Task<Result<SearchTermModel>> Update(SearchTermModel searchTermModel);

        Task<Result> Delete(int id);

        /// <summary>
        /// Records or increments a search query occurrence with its result count.
        /// </summary>
        Task<Result> RecordSearchAsync(string keyword, long resultCount, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns top popular search terms that returned results.
        /// </summary>
        Task<Result<List<string>>> GetPopularSearchTermsAsync(int count = 6, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns search term suggestions matching prefix.
        /// </summary>
        Task<Result<List<string>>> GetSuggestionsAsync(string prefix, int count = 5, CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns search terms that returned 0 results (unmet demand / missing catalog).
        /// </summary>
        Task<Result<PaginatedList<SearchTermModel>>> GetZeroResultListAsync(GridDataBound dataGrid);
    }
}