using EFCoreSecondLevelCacheInterceptor;
using Hydra.Common.Core.Interfaces;
using Hydra.Common.Core.Models;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Kernel.Extension;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Hydra.Common.Api.Services
{
    public class SearchTermService : ISearchTermService
    {
        private const int MaxKeywordLength = 50;
        private const int MinKeywordLength = 2;
        private const string LikeEscape = @"\";

        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;
        private readonly ILogger<SearchTermService> _logger;

        public SearchTermService(
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IStringLocalizer<SharedResource> sharedlocalizer,
            ILogger<SearchTermService> logger)
        {
            _sharedlocalizer = sharedlocalizer;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _logger = logger;
        }

        public async Task<Result<PaginatedList<SearchTermModel>>> GetList(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<SearchTermModel>>();

            var list = await (from searchTerm in _queryRepository.Table<SearchTerm>()
                              select new SearchTermModel()
                              {
                                  Id = searchTerm.Id,
                                  Keyword = searchTerm.Keyword,
                                  Count = searchTerm.Count,
                                  LastSearchedOnUtc = searchTerm.LastSearchedOnUtc,
                                  LastResultCount = searchTerm.LastResultCount,
                              }).OrderByDescending(x => x.Count).ThenByDescending(x => x.LastSearchedOnUtc).ToPaginatedListAsync(dataGrid);

            result.Data = list;
            return result;
        }

        public async Task<Result<SearchTermModel>> GetById(int id)
        {
            var result = new Result<SearchTermModel>();
            var searchTerm = await _queryRepository.Table<SearchTerm>().FirstOrDefaultAsync(x => x.Id == id);
            if (searchTerm is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["SearchTermNotFound"];
                return result;
            }

            result.Data = new SearchTermModel()
            {
                Id = searchTerm.Id,
                Keyword = searchTerm.Keyword,
                Count = searchTerm.Count,
                LastSearchedOnUtc = searchTerm.LastSearchedOnUtc,
                LastResultCount = searchTerm.LastResultCount,
            };

            return result;
        }

        public async Task<Result<SearchTermModel>> Add(SearchTermModel searchTermModel)
        {
            var result = new Result<SearchTermModel>();
            try
            {
                var normalized = NormalizeKeyword(searchTermModel.Keyword);
                if (string.IsNullOrEmpty(normalized) || normalized.Length < MinKeywordLength)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = "Invalid keyword";
                    return result;
                }

                bool isExist = await _queryRepository.Table<SearchTerm>().AnyAsync(x => x.Keyword == normalized);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["IdAlreadyExists"];
                    result.Errors.Add(new Error(nameof(searchTermModel.Id), _sharedlocalizer["IdAlreadyExists"]));
                    return result;
                }

                var searchTerm = new SearchTerm()
                {
                    Keyword = normalized,
                    Count = searchTermModel.Count <= 0 ? 1 : searchTermModel.Count,
                    LastSearchedOnUtc = DateTime.UtcNow,
                    LastResultCount = searchTermModel.LastResultCount,
                };

                await _commandRepository.InsertAsync(searchTerm);
                await _commandRepository.SaveChangesAsync();

                searchTermModel.Id = searchTerm.Id;
                searchTermModel.Keyword = searchTerm.Keyword;
                searchTermModel.LastSearchedOnUtc = searchTerm.LastSearchedOnUtc;
                result.Data = searchTermModel;

                return result;
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error adding search term");
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        public async Task<Result<SearchTermModel>> Update(SearchTermModel searchTermModel)
        {
            var result = new Result<SearchTermModel>();
            try
            {
                var searchTerm = await _queryRepository.Table<SearchTerm>().FirstOrDefaultAsync(x => x.Id == searchTermModel.Id);
                if (searchTerm is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["SearchTermNotFound"];
                    return result;
                }

                var normalized = NormalizeKeyword(searchTermModel.Keyword);
                if (string.IsNullOrEmpty(normalized) || normalized.Length < MinKeywordLength)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = "Invalid keyword";
                    return result;
                }

                bool isExist = await _queryRepository.Table<SearchTerm>().AnyAsync(x => x.Id != searchTermModel.Id && x.Keyword == normalized);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["IdAlreadyExists"];
                    result.Errors.Add(new Error(nameof(searchTermModel.Id), _sharedlocalizer["IdAlreadyExists"]));
                    return result;
                }

                searchTerm.Keyword = normalized;
                searchTerm.Count = searchTermModel.Count;
                searchTerm.LastResultCount = searchTermModel.LastResultCount;

                _commandRepository.Update(searchTerm);
                await _commandRepository.SaveChangesAsync();

                result.Data = searchTermModel;
                return result;
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error updating search term {Id}", searchTermModel.Id);
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        public async Task<Result> Delete(int id)
        {
            var result = new Result();
            var searchTerm = await _queryRepository.Table<SearchTerm>().FirstOrDefaultAsync(x => x.Id == id);
            if (searchTerm is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["SearchTermNotFound"];
                return result;
            }

            _commandRepository.Delete(searchTerm);
            await _commandRepository.SaveChangesAsync();

            return result;
        }

        public async Task<Result> RecordSearchAsync(string keyword, long resultCount, CancellationToken cancellationToken = default)
        {
            var result = new Result();
            var normalized = NormalizeKeyword(keyword);
            if (string.IsNullOrEmpty(normalized) || normalized.Length < MinKeywordLength)
            {
                return result;
            }

            try
            {
                var existing = await _queryRepository.Table<SearchTerm>()
                    .FirstOrDefaultAsync(x => x.Keyword == normalized, cancellationToken);

                if (existing != null)
                {
                    existing.Count += 1;
                    existing.LastSearchedOnUtc = DateTime.UtcNow;
                    existing.LastResultCount = resultCount;
                    _commandRepository.Update(existing);
                }
                else
                {
                    var newTerm = new SearchTerm
                    {
                        Keyword = normalized,
                        Count = 1,
                        LastSearchedOnUtc = DateTime.UtcNow,
                        LastResultCount = resultCount
                    };
                    await _commandRepository.InsertAsync(newTerm, cancellationToken);
                }

                await _commandRepository.SaveChangesAsync(cancellationToken);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to record search term '{Keyword}'", keyword);
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = ex.Message;
                return result;
            }
        }

        public async Task<Result<List<string>>> GetPopularSearchTermsAsync(int count = 6, CancellationToken cancellationToken = default)
        {
            var result = new Result<List<string>>();
            var take = Math.Clamp(count <= 0 ? 6 : count, 1, 20);

            try
            {
                var popular = await _queryRepository.Table<SearchTerm>()
                    .AsNoTracking()
                    .Where(x => x.LastResultCount > 0)
                    .OrderByDescending(x => x.Count)
                    .ThenByDescending(x => x.LastSearchedOnUtc)
                    .Take(take)
                    .Select(x => x.Keyword)
                    .Cacheable()
                    .ToListAsync(cancellationToken);

                result.Data = popular;
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching popular search terms");
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = ex.Message;
                result.Data = new List<string>();
                return result;
            }
        }

        public async Task<Result<List<string>>> GetSuggestionsAsync(string prefix, int count = 5, CancellationToken cancellationToken = default)
        {
            var result = new Result<List<string>>();
            var normalized = NormalizeKeyword(prefix);
            if (string.IsNullOrEmpty(normalized) || normalized.Length < MinKeywordLength)
            {
                result.Data = new List<string>();
                return result;
            }

            var take = Math.Clamp(count <= 0 ? 5 : count, 1, 15);
            var pattern = $"{EscapeLikePattern(normalized)}%";

            try
            {
                var suggestions = await _queryRepository.Table<SearchTerm>()
                    .AsNoTracking()
                    .Where(x => x.LastResultCount > 0 && EF.Functions.ILike(x.Keyword, pattern, LikeEscape))
                    .OrderByDescending(x => x.Count)
                    .ThenByDescending(x => x.LastSearchedOnUtc)
                    .Take(take)
                    .Select(x => x.Keyword)
                    .ToListAsync(cancellationToken);

                result.Data = suggestions;
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching search suggestions for '{Prefix}'", prefix);
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = ex.Message;
                result.Data = new List<string>();
                return result;
            }
        }

        public async Task<Result<PaginatedList<SearchTermModel>>> GetZeroResultListAsync(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<SearchTermModel>>();

            var list = await (from searchTerm in _queryRepository.Table<SearchTerm>()
                              where searchTerm.LastResultCount == 0
                              select new SearchTermModel()
                              {
                                  Id = searchTerm.Id,
                                  Keyword = searchTerm.Keyword,
                                  Count = searchTerm.Count,
                                  LastSearchedOnUtc = searchTerm.LastSearchedOnUtc,
                                  LastResultCount = searchTerm.LastResultCount,
                              }).OrderByDescending(x => x.Count).ThenByDescending(x => x.LastSearchedOnUtc).ToPaginatedListAsync(dataGrid);

            result.Data = list;
            return result;
        }

        private static string NormalizeKeyword(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            var trimmed = input.Trim()
                .Replace('ي', 'ی')
                .Replace('ك', 'ک');

            if (trimmed.Length > MaxKeywordLength)
            {
                trimmed = trimmed.Substring(0, MaxKeywordLength);
            }

            return trimmed;
        }

        private static string EscapeLikePattern(string value)
        {
            return value
                .Replace(@"\", @"\\", StringComparison.Ordinal)
                .Replace("%", @"\%", StringComparison.Ordinal)
                .Replace("_", @"\_", StringComparison.Ordinal);
        }
    }
}
