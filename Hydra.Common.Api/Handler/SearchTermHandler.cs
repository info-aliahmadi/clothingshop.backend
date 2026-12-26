using System.Security.Claims;
using Hydra.Common.Core.Interfaces;
using Hydra.Common.Core.Models;
using Hydra.Kernel.GeneralModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Common.Api.Handler
{
    public static class SearchTermHandler
    {
        public static async Task<IResult> GetList(ISearchTermService searchTermService, GridDataBound dataGrid)
        {
            var result = await searchTermService.GetList(dataGrid);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetZeroResultList(ISearchTermService searchTermService, GridDataBound dataGrid)
        {
            var result = await searchTermService.GetZeroResultListAsync(dataGrid);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetSearchTermById(ISearchTermService searchTermService, int searchTermId)
        {
            var result = await searchTermService.GetById(searchTermId);
            return Results.Ok(result);
        }

        public static async Task<IResult> AddSearchTerm(ClaimsPrincipal userClaim, ISearchTermService searchTermService, [FromBody] SearchTermModel searchTermModel)
        {
            var result = await searchTermService.Add(searchTermModel);
            return Results.Ok(result);
        }

        public static async Task<IResult> UpdateSearchTerm(ClaimsPrincipal userClaim, ISearchTermService searchTermService, [FromBody] SearchTermModel searchTermModel)
        {
            var result = await searchTermService.Update(searchTermModel);
            return Results.Ok(result);
        }

        public static async Task<IResult> DeleteSearchTerm(ISearchTermService searchTermService, int searchTermId)
        {
            var result = await searchTermService.Delete(searchTermId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetPopularSearchTerms(ISearchTermService searchTermService, int? count, CancellationToken cancellationToken)
        {
            var result = await searchTermService.GetPopularSearchTermsAsync(count ?? 6, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetSearchSuggestions(ISearchTermService searchTermService, string? prefix, int? count, CancellationToken cancellationToken)
        {
            var result = await searchTermService.GetSuggestionsAsync(prefix ?? string.Empty, count ?? 5, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> RecordSearch(ISearchTermService searchTermService, [FromBody] RecordSearchRequest request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Keyword))
            {
                return Results.Ok(new Result { Status = ResultStatusEnum.NotFound });
            }

            var result = await searchTermService.RecordSearchAsync(request.Keyword, request.ResultCount, cancellationToken);
            return Results.Ok(result);
        }
    }

    public class RecordSearchRequest
    {
        public string Keyword { get; set; } = string.Empty;
        public long ResultCount { get; set; }
    }
}
