using Hydra.Kernel.GeneralModels;
using Hydra.Socials.Core.Instagram.Models;

namespace Hydra.Socials.Core.Instagram.Interfaces
{
    public interface IInstagramCommentService
    {
        Task<Result<List<InstagramCommentModel>>> GetCommentsAsync(string? mediaId = null, int take = 50);
        Task<Result> SyncRecentCommentsAsync(int mediaLimit = 10);
        Task<Result> ReplyAsync(InstagramCommentReplyModel model);
        Task<Result> PrivateReplyAsync(InstagramCommentReplyModel model);
        Task<Result> HideAsync(InstagramCommentHideModel model);
        Task<Result> DeleteAsync(string externalCommentId);

        Task<Result<List<InstagramCommentRuleModel>>> GetRulesAsync();
        Task<Result<InstagramCommentRuleModel>> UpsertRuleAsync(InstagramCommentRuleUpsertModel model);
        Task<Result> DeleteRuleAsync(int ruleId);

        Task ProcessWebhookPayloadAsync(string rawBody);

        /// <summary>Hangfire entry.</summary>
        Task SyncDueAsync();
    }
}
