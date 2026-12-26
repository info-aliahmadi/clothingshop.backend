using Hydra.Crm.Core.Interfaces;
using Hydra.Crm.Core.Models.Push;
using Hydra.Kernel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Hydra.Crm.Api.Handler
{
    public static class PushSubscriptionHandler
    {
        public static IResult GetVapidPublicKey(IPushSubscriptionService pushService)
        {
            var key = pushService.GetPublicVapidKey();
            if (string.IsNullOrWhiteSpace(key))
            {
                return Results.Ok(new { publicKey = (string?)null, enabled = false });
            }

            return Results.Ok(new { publicKey = key, enabled = true });
        }

        public static async Task<IResult> Subscribe(
            ClaimsPrincipal userClaim,
            IPushSubscriptionService pushService,
            [FromBody] PushSubscriptionModel model)
        {
            var userId = userClaim.GetUserId();
            var result = await pushService.SubscribeAsync(userId, model);
            return Results.Ok(result);
        }

        public static async Task<IResult> Unsubscribe(
            ClaimsPrincipal userClaim,
            IPushSubscriptionService pushService,
            [FromBody] PushSubscriptionModel model)
        {
            var userId = userClaim.GetUserId();
            var result = await pushService.UnsubscribeAsync(userId, model.Endpoint);
            return Results.Ok(result);
        }
    }
}
