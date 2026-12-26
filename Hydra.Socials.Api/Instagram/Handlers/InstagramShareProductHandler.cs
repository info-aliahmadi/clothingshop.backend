using System.Security.Claims;
using Hydra.Kernel;
using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Socials.Api.Instagram.Handlers
{
    public static class InstagramShareProductHandler
    {
        public static async Task<IResult> GetDraft(IInstagramShareProductService service, int productId)
        {
            var result = await service.GetDraftAsync(productId);
            return Results.Ok(result);
        }

        public static async Task<IResult> Share(
            ClaimsPrincipal user,
            IInstagramShareProductService service,
            [FromBody] InstagramShareProductModel model)
        {
            var result = await service.ShareAsync(user.GetUserId(), model);
            return Results.Ok(result);
        }
    }
}
