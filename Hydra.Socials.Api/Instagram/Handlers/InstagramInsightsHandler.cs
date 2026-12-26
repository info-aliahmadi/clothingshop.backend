using Hydra.Socials.Core.Instagram.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Hydra.Socials.Api.Instagram.Handlers
{
    public static class InstagramInsightsHandler
    {
        public static async Task<IResult> GetDashboard(IInstagramInsightsService service, int? mediaLimit)
        {
            var result = await service.GetDashboardAsync(mediaLimit ?? 12);
            return Results.Ok(result);
        }
    }
}
