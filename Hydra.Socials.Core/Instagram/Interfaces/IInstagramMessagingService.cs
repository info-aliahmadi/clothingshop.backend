using Hydra.Kernel.GeneralModels;
using Hydra.Socials.Core.Instagram.Models;

namespace Hydra.Socials.Core.Instagram.Interfaces
{
    public interface IInstagramMessagingService
    {
        Task<Result<List<InstagramConversationModel>>> GetConversationsAsync();
        Task<Result<InstagramConversationDetailModel>> GetConversationDetailAsync(int conversationId);
        Task<Result> MarkConversationReadAsync(int conversationId);
        Task<Result<int>> GetUnreadCountAsync();
        Task<Result<InstagramMessageModel>> ReplyAsync(int adminUserId, InstagramReplyModel model);
        Task ProcessWebhookPayloadAsync(string rawBody);
        bool VerifyWebhookSignature(string rawBody, string? signatureHeader);
        string? VerifyWebhookChallenge(string mode, string verifyToken, string challenge);
    }
}
