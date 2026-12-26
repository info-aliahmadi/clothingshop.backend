using Hydra.Socials.Core.Instagram.Models.Graph;

namespace Hydra.Socials.Core.Instagram.Interfaces
{
    public interface IInstagramGraphClient
    {
        Task<InstagramTokenResponse?> ExchangeCodeForTokenAsync(string code, CancellationToken cancellationToken = default);
        Task<InstagramTokenResponse?> ExchangeForLongLivedTokenAsync(string shortLivedToken, CancellationToken cancellationToken = default);
        Task<InstagramPageAccountResult?> ResolveInstagramBusinessAccountAsync(string userAccessToken, CancellationToken cancellationToken = default);
        Task<InstagramUserProfile?> GetInstagramProfileAsync(string igUserId, string accessToken, CancellationToken cancellationToken = default);
        Task<InstagramSendMessageResult> SendTextMessageAsync(string igUserId, string pageOrUserAccessToken, string recipientIgSid, string text, bool useHumanAgentTag, CancellationToken cancellationToken = default);
        Task<InstagramUserProfile?> GetParticipantProfileAsync(string igUserId, string participantIgSid, string accessToken, CancellationToken cancellationToken = default);

        Task<InstagramContainerResult> CreateImageContainerAsync(string igUserId, string accessToken, string imageUrl, string? caption, bool isCarouselItem, CancellationToken cancellationToken = default);
        Task<InstagramContainerResult> CreateVideoContainerAsync(string igUserId, string accessToken, string videoUrl, string? caption, bool isCarouselItem, string? coverUrl, bool shareToFeed, bool isReel, CancellationToken cancellationToken = default);
        Task<InstagramContainerResult> CreateCarouselContainerAsync(string igUserId, string accessToken, IEnumerable<string> childContainerIds, string? caption, CancellationToken cancellationToken = default);
        Task<InstagramContainerStatus?> GetContainerStatusAsync(string containerId, string accessToken, CancellationToken cancellationToken = default);
        Task<InstagramPublishResult> PublishContainerAsync(string igUserId, string accessToken, string containerId, CancellationToken cancellationToken = default);
        Task<string?> GetMediaPermalinkAsync(string mediaId, string accessToken, CancellationToken cancellationToken = default);
        Task<List<InstagramRemoteMediaItem>> GetUserMediaAsync(string igUserId, string accessToken, int limit = 25, CancellationToken cancellationToken = default);

        Task<List<InstagramGraphComment>> GetMediaCommentsAsync(string mediaId, string accessToken, int limit = 50, CancellationToken cancellationToken = default);
        Task<InstagramSendMessageResult> ReplyToCommentAsync(string commentId, string accessToken, string message, CancellationToken cancellationToken = default);
        Task<InstagramSendMessageResult> PrivateReplyToCommentAsync(string igUserId, string accessToken, string commentId, string message, CancellationToken cancellationToken = default);
        Task<InstagramSendMessageResult> HideCommentAsync(string commentId, string accessToken, bool hide, CancellationToken cancellationToken = default);
        Task<InstagramSendMessageResult> DeleteCommentAsync(string commentId, string accessToken, CancellationToken cancellationToken = default);

        Task<List<InstagramInsightMetric>> GetAccountInsightsAsync(
            string igUserId,
            string accessToken,
            IEnumerable<string> metrics,
            string period = "day",
            CancellationToken cancellationToken = default);

        Task<List<InstagramInsightMetric>> GetMediaInsightsAsync(
            string mediaId,
            string accessToken,
            IEnumerable<string> metrics,
            CancellationToken cancellationToken = default);
    }
}
