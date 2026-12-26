using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Socials.Api.Instagram.Handlers
{
    public static class InstagramCommentHandler
    {
        public static async Task<IResult> GetComments(
            IInstagramCommentService service,
            string? mediaId,
            int? take)
        {
            var result = await service.GetCommentsAsync(mediaId, take ?? 50);
            return Results.Ok(result);
        }

        public static async Task<IResult> SyncComments(IInstagramCommentService service)
        {
            var result = await service.SyncRecentCommentsAsync();
            return Results.Ok(result);
        }

        public static async Task<IResult> Reply(
            IInstagramCommentService service,
            [FromBody] InstagramCommentReplyModel model)
        {
            var result = await service.ReplyAsync(model);
            return Results.Ok(result);
        }

        public static async Task<IResult> PrivateReply(
            IInstagramCommentService service,
            [FromBody] InstagramCommentReplyModel model)
        {
            var result = await service.PrivateReplyAsync(model);
            return Results.Ok(result);
        }

        public static async Task<IResult> Hide(
            IInstagramCommentService service,
            [FromBody] InstagramCommentHideModel model)
        {
            var result = await service.HideAsync(model);
            return Results.Ok(result);
        }

        public static async Task<IResult> Delete(IInstagramCommentService service, string externalCommentId)
        {
            var result = await service.DeleteAsync(externalCommentId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetRules(IInstagramCommentService service)
        {
            var result = await service.GetRulesAsync();
            return Results.Ok(result);
        }

        public static async Task<IResult> UpsertRule(
            IInstagramCommentService service,
            [FromBody] InstagramCommentRuleUpsertModel model)
        {
            var result = await service.UpsertRuleAsync(model);
            return Results.Ok(result);
        }

        public static async Task<IResult> DeleteRule(IInstagramCommentService service, int ruleId)
        {
            var result = await service.DeleteRuleAsync(ruleId);
            return Results.Ok(result);
        }
    }
}
