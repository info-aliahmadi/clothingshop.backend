using System.Security.Claims;
using Hydra.Kernel;
using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Socials.Api.Instagram.Handlers
{
    public static class InstagramInboxHandler
    {
        public static async Task<IResult> GetConversations(IInstagramMessagingService service)
        {
            var result = await service.GetConversationsAsync();
            return Results.Ok(result);
        }

        public static async Task<IResult> GetConversationDetail(IInstagramMessagingService service, int conversationId)
        {
            var result = await service.GetConversationDetailAsync(conversationId);
            return Results.Ok(result);
        }

        public static async Task<IResult> ReadConversation(IInstagramMessagingService service, int conversationId)
        {
            var result = await service.MarkConversationReadAsync(conversationId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetUnreadCount(IInstagramMessagingService service)
        {
            var result = await service.GetUnreadCountAsync();
            return Results.Ok(result);
        }

        public static async Task<IResult> Reply(
            ClaimsPrincipal user,
            IInstagramMessagingService service,
            [FromBody] InstagramReplyModel model)
        {
            var userId = user.GetUserId();
            var result = await service.ReplyAsync(userId, model);
            return Results.Ok(result);
        }
    }
}
