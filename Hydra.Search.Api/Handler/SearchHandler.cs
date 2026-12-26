using System.Security.Claims;
using Hydra.Kernel;
using Hydra.Search.Api.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Hydra.Search.Api.Handler
{
    public static class SearchHandler
    {
        public static async Task<IResult> Global(
            ClaimsPrincipal userClaim,
            IGlobalSearchService searchService,
            string? q,
            int? takePerType)
        {
            var userId = userClaim.GetUserId();
            var result = await searchService.SearchAsync(userId, q ?? string.Empty, takePerType ?? 5);
            return Results.Ok(result);
        }
    }
}
