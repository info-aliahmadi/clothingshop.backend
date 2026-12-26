using System.Text.Json.Serialization;

namespace Hydra.Socials.Core.Instagram.Models.Graph
{
    public class InstagramTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("token_type")]
        public string? TokenType { get; set; }

        [JsonPropertyName("expires_in")]
        public long? ExpiresIn { get; set; }
    }

    public class InstagramPageAccountResult
    {
        public string PageId { get; set; } = string.Empty;
        public string? PageName { get; set; }
        public string? PageAccessToken { get; set; }
        public string InstagramUserId { get; set; } = string.Empty;
    }

    public class InstagramUserProfile
    {
        public string Id { get; set; } = string.Empty;
        public string? Username { get; set; }
        public string? Name { get; set; }
        public string? ProfilePictureUrl { get; set; }
    }

    public class InstagramSendMessageResult
    {
        public bool Succeeded { get; set; }
        public string? MessageId { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class InstagramContainerResult
    {
        public bool Succeeded { get; set; }
        public string? ContainerId { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class InstagramPublishResult
    {
        public bool Succeeded { get; set; }
        public string? MediaId { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class InstagramContainerStatus
    {
        public string? StatusCode { get; set; }
        public string? Id { get; set; }
        public string? Status { get; set; }
    }

    public class InstagramRemoteMediaItem
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("caption")]
        public string? Caption { get; set; }

        [JsonPropertyName("media_type")]
        public string? MediaType { get; set; }

        [JsonPropertyName("media_url")]
        public string? MediaUrl { get; set; }

        [JsonPropertyName("thumbnail_url")]
        public string? ThumbnailUrl { get; set; }

        [JsonPropertyName("permalink")]
        public string? Permalink { get; set; }

        [JsonPropertyName("timestamp")]
        public string? Timestamp { get; set; }
    }

    public class InstagramGraphComment
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [JsonPropertyName("timestamp")]
        public string? Timestamp { get; set; }

        [JsonPropertyName("hidden")]
        public bool? Hidden { get; set; }

        [JsonPropertyName("username")]
        public string? Username { get; set; }

        [JsonPropertyName("from")]
        public InstagramCommentFrom? From { get; set; }

        [JsonPropertyName("parent_id")]
        public string? ParentId { get; set; }
    }

    public class InstagramCommentFrom
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("username")]
        public string? Username { get; set; }
    }

    public class InstagramInsightMetric
    {
        public string Name { get; set; } = string.Empty;
        public string Period { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string? Description { get; set; }
        public List<InstagramInsightValue> Values { get; set; } = [];
    }

    public class InstagramInsightValue
    {
        public long Value { get; set; }
        public DateTime? EndTimeUtc { get; set; }
    }
}
