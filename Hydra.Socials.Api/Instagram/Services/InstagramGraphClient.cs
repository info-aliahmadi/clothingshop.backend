using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hydra.Socials.Core.Instagram.Configuration;
using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models.Graph;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramGraphClient : IInstagramGraphClient
    {
        private readonly HttpClient _httpClient;
        private readonly InstagramOptions _options;
        private readonly ILogger<InstagramGraphClient> _logger;
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public InstagramGraphClient(
            HttpClient httpClient,
            IOptions<InstagramOptions> options,
            ILogger<InstagramGraphClient> logger)
        {
            _httpClient = httpClient;
            _options = options.Value;
            _logger = logger;
            _httpClient.BaseAddress = new Uri($"https://graph.facebook.com/{_options.GraphApiVersion}/");
        }

        public async Task<InstagramTokenResponse?> ExchangeCodeForTokenAsync(string code, CancellationToken cancellationToken = default)
        {
            var url =
                $"oauth/access_token?client_id={Uri.EscapeDataString(_options.AppId)}" +
                $"&client_secret={Uri.EscapeDataString(_options.AppSecret)}" +
                $"&redirect_uri={Uri.EscapeDataString(_options.RedirectUri)}" +
                $"&code={Uri.EscapeDataString(code)}";

            return await GetAsync<InstagramTokenResponse>(url, cancellationToken);
        }

        public async Task<InstagramTokenResponse?> ExchangeForLongLivedTokenAsync(string shortLivedToken, CancellationToken cancellationToken = default)
        {
            var url =
                $"oauth/access_token?grant_type=fb_exchange_token" +
                $"&client_id={Uri.EscapeDataString(_options.AppId)}" +
                $"&client_secret={Uri.EscapeDataString(_options.AppSecret)}" +
                $"&fb_exchange_token={Uri.EscapeDataString(shortLivedToken)}";

            return await GetAsync<InstagramTokenResponse>(url, cancellationToken);
        }

        public async Task<InstagramPageAccountResult?> ResolveInstagramBusinessAccountAsync(string userAccessToken, CancellationToken cancellationToken = default)
        {
            var pages = await GetAsync<GraphDataEnvelope<PageNode>>(
                $"me/accounts?fields=id,name,access_token,instagram_business_account{{id}}&access_token={Uri.EscapeDataString(userAccessToken)}",
                cancellationToken);

            var page = pages?.Data?.FirstOrDefault(p => p.InstagramBusinessAccount?.Id != null);
            if (page?.InstagramBusinessAccount?.Id == null)
            {
                return null;
            }

            return new InstagramPageAccountResult
            {
                PageId = page.Id ?? string.Empty,
                PageName = page.Name,
                PageAccessToken = page.AccessToken,
                InstagramUserId = page.InstagramBusinessAccount.Id
            };
        }

        public async Task<InstagramUserProfile?> GetInstagramProfileAsync(string igUserId, string accessToken, CancellationToken cancellationToken = default)
        {
            var profile = await GetAsync<IgProfileNode>(
                $"{igUserId}?fields=id,username,name,profile_picture_url&access_token={Uri.EscapeDataString(accessToken)}",
                cancellationToken);

            if (profile?.Id == null)
            {
                return null;
            }

            return new InstagramUserProfile
            {
                Id = profile.Id,
                Username = profile.Username,
                Name = profile.Name,
                ProfilePictureUrl = profile.ProfilePictureUrl
            };
        }

        public async Task<InstagramUserProfile?> GetParticipantProfileAsync(string igUserId, string participantIgSid, string accessToken, CancellationToken cancellationToken = default)
        {
            // Best-effort; Meta may restrict participant fields.
            var profile = await GetAsync<IgProfileNode>(
                $"{participantIgSid}?fields=id,username,name,profile_pic&access_token={Uri.EscapeDataString(accessToken)}",
                cancellationToken);

            if (profile?.Id == null)
            {
                return new InstagramUserProfile { Id = participantIgSid };
            }

            return new InstagramUserProfile
            {
                Id = profile.Id,
                Username = profile.Username,
                Name = profile.Name,
                ProfilePictureUrl = profile.ProfilePictureUrl ?? profile.ProfilePic
            };
        }

        public async Task<InstagramSendMessageResult> SendTextMessageAsync(
            string igUserId,
            string pageOrUserAccessToken,
            string recipientIgSid,
            string text,
            bool useHumanAgentTag,
            CancellationToken cancellationToken = default)
        {
            var payload = new Dictionary<string, object?>
            {
                ["recipient"] = new { id = recipientIgSid },
                ["message"] = new { text }
            };

            if (useHumanAgentTag)
            {
                payload["tag"] = "HUMAN_AGENT";
            }

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $"{igUserId}/messages?access_token={Uri.EscapeDataString(pageOrUserAccessToken)}")
                {
                    Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
                };

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Instagram send message failed: {Status} {Body}", response.StatusCode, body);
                    return new InstagramSendMessageResult
                    {
                        Succeeded = false,
                        ErrorMessage = ExtractGraphError(body) ?? $"Send failed ({(int)response.StatusCode})"
                    };
                }

                var parsed = JsonSerializer.Deserialize<SendMessageResponse>(body, JsonOptions);
                return new InstagramSendMessageResult
                {
                    Succeeded = true,
                    MessageId = parsed?.MessageId
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Instagram send message exception");
                return new InstagramSendMessageResult
                {
                    Succeeded = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<InstagramContainerResult> CreateImageContainerAsync(
            string igUserId,
            string accessToken,
            string imageUrl,
            string? caption,
            bool isCarouselItem,
            CancellationToken cancellationToken = default)
        {
            var form = new Dictionary<string, string>
            {
                ["image_url"] = imageUrl,
                ["access_token"] = accessToken
            };
            if (!string.IsNullOrWhiteSpace(caption) && !isCarouselItem)
            {
                form["caption"] = caption;
            }

            if (isCarouselItem)
            {
                form["is_carousel_item"] = "true";
            }

            return await PostFormContainerAsync($"{igUserId}/media", form, cancellationToken);
        }

        public async Task<InstagramContainerResult> CreateVideoContainerAsync(
            string igUserId,
            string accessToken,
            string videoUrl,
            string? caption,
            bool isCarouselItem,
            string? coverUrl,
            bool shareToFeed,
            bool isReel,
            CancellationToken cancellationToken = default)
        {
            var form = new Dictionary<string, string>
            {
                ["video_url"] = videoUrl,
                ["access_token"] = accessToken,
                ["media_type"] = isReel ? "REELS" : "VIDEO"
            };

            if (!string.IsNullOrWhiteSpace(caption) && !isCarouselItem)
            {
                form["caption"] = caption;
            }

            if (isCarouselItem)
            {
                form["is_carousel_item"] = "true";
            }

            if (!string.IsNullOrWhiteSpace(coverUrl))
            {
                form["cover_url"] = coverUrl;
            }

            if (isReel)
            {
                form["share_to_feed"] = shareToFeed ? "true" : "false";
            }

            return await PostFormContainerAsync($"{igUserId}/media", form, cancellationToken);
        }

        public async Task<InstagramContainerResult> CreateCarouselContainerAsync(
            string igUserId,
            string accessToken,
            IEnumerable<string> childContainerIds,
            string? caption,
            CancellationToken cancellationToken = default)
        {
            var form = new Dictionary<string, string>
            {
                ["media_type"] = "CAROUSEL",
                ["children"] = string.Join(",", childContainerIds),
                ["access_token"] = accessToken
            };
            if (!string.IsNullOrWhiteSpace(caption))
            {
                form["caption"] = caption;
            }

            return await PostFormContainerAsync($"{igUserId}/media", form, cancellationToken);
        }

        public async Task<InstagramContainerStatus?> GetContainerStatusAsync(
            string containerId,
            string accessToken,
            CancellationToken cancellationToken = default)
        {
            var node = await GetAsync<ContainerStatusNode>(
                $"{containerId}?fields=status_code,status&access_token={Uri.EscapeDataString(accessToken)}",
                cancellationToken);

            if (node == null)
            {
                return null;
            }

            return new InstagramContainerStatus
            {
                Id = node.Id,
                StatusCode = node.StatusCode,
                Status = node.Status
            };
        }

        public async Task<InstagramPublishResult> PublishContainerAsync(
            string igUserId,
            string accessToken,
            string containerId,
            CancellationToken cancellationToken = default)
        {
            var form = new Dictionary<string, string>
            {
                ["creation_id"] = containerId,
                ["access_token"] = accessToken
            };

            try
            {
                using var content = new FormUrlEncodedContent(form);
                using var response = await _httpClient.PostAsync($"{igUserId}/media_publish", content, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Instagram publish failed: {Status} {Body}", response.StatusCode, body);
                    return new InstagramPublishResult
                    {
                        Succeeded = false,
                        ErrorMessage = ExtractGraphError(body) ?? $"Publish failed ({(int)response.StatusCode})"
                    };
                }

                var parsed = JsonSerializer.Deserialize<IdNode>(body, JsonOptions);
                return new InstagramPublishResult
                {
                    Succeeded = !string.IsNullOrWhiteSpace(parsed?.Id),
                    MediaId = parsed?.Id,
                    ErrorMessage = string.IsNullOrWhiteSpace(parsed?.Id) ? "Empty media id" : null
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Instagram publish exception");
                return new InstagramPublishResult { Succeeded = false, ErrorMessage = ex.Message };
            }
        }

        public async Task<string?> GetMediaPermalinkAsync(string mediaId, string accessToken, CancellationToken cancellationToken = default)
        {
            var node = await GetAsync<PermalinkNode>(
                $"{mediaId}?fields=permalink&access_token={Uri.EscapeDataString(accessToken)}",
                cancellationToken);
            return node?.Permalink;
        }

        public async Task<List<InstagramRemoteMediaItem>> GetUserMediaAsync(
            string igUserId,
            string accessToken,
            int limit = 25,
            CancellationToken cancellationToken = default)
        {
            var capped = Math.Clamp(limit, 1, 50);
            var envelope = await GetAsync<GraphDataEnvelope<InstagramRemoteMediaItem>>(
                $"{igUserId}/media?fields=id,caption,media_type,media_url,thumbnail_url,permalink,timestamp&limit={capped}&access_token={Uri.EscapeDataString(accessToken)}",
                cancellationToken);
            return envelope?.Data ?? [];
        }

        public async Task<List<InstagramGraphComment>> GetMediaCommentsAsync(
            string mediaId,
            string accessToken,
            int limit = 50,
            CancellationToken cancellationToken = default)
        {
            var capped = Math.Clamp(limit, 1, 100);
            var envelope = await GetAsync<GraphDataEnvelope<InstagramGraphComment>>(
                $"{mediaId}/comments?fields=id,text,timestamp,username,hidden,from,parent_id&limit={capped}&access_token={Uri.EscapeDataString(accessToken)}",
                cancellationToken);
            return envelope?.Data ?? [];
        }

        public async Task<InstagramSendMessageResult> ReplyToCommentAsync(
            string commentId,
            string accessToken,
            string message,
            CancellationToken cancellationToken = default)
        {
            var form = new Dictionary<string, string>
            {
                ["message"] = message,
                ["access_token"] = accessToken
            };
            return await PostFormSimpleAsync($"{commentId}/replies", form, cancellationToken);
        }

        public async Task<InstagramSendMessageResult> PrivateReplyToCommentAsync(
            string igUserId,
            string accessToken,
            string commentId,
            string message,
            CancellationToken cancellationToken = default)
        {
            var payload = new Dictionary<string, object?>
            {
                ["recipient"] = new { comment_id = commentId },
                ["message"] = new { text = message }
            };

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"{igUserId}/messages?access_token={Uri.EscapeDataString(accessToken)}")
                {
                    Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
                };

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Instagram private reply failed: {Status} {Body}", response.StatusCode, body);
                    return new InstagramSendMessageResult
                    {
                        Succeeded = false,
                        ErrorMessage = ExtractGraphError(body) ?? $"Private reply failed ({(int)response.StatusCode})"
                    };
                }

                var parsed = JsonSerializer.Deserialize<SendMessageResponse>(body, JsonOptions);
                return new InstagramSendMessageResult
                {
                    Succeeded = true,
                    MessageId = parsed?.MessageId
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Instagram private reply exception");
                return new InstagramSendMessageResult { Succeeded = false, ErrorMessage = ex.Message };
            }
        }

        public async Task<InstagramSendMessageResult> HideCommentAsync(
            string commentId,
            string accessToken,
            bool hide,
            CancellationToken cancellationToken = default)
        {
            // Meta accepts both hide= and hidden= depending on API version; send hide.
            var form = new Dictionary<string, string>
            {
                ["hide"] = hide ? "true" : "false",
                ["access_token"] = accessToken
            };
            return await PostFormSimpleAsync(commentId, form, cancellationToken);
        }

        public async Task<InstagramSendMessageResult> DeleteCommentAsync(
            string commentId,
            string accessToken,
            CancellationToken cancellationToken = default)
        {
            try
            {
                using var response = await _httpClient.DeleteAsync(
                    $"{commentId}?access_token={Uri.EscapeDataString(accessToken)}",
                    cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Instagram delete comment failed: {Status} {Body}", response.StatusCode, body);
                    return new InstagramSendMessageResult
                    {
                        Succeeded = false,
                        ErrorMessage = ExtractGraphError(body) ?? $"Delete failed ({(int)response.StatusCode})"
                    };
                }

                return new InstagramSendMessageResult { Succeeded = true };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Instagram delete comment exception");
                return new InstagramSendMessageResult { Succeeded = false, ErrorMessage = ex.Message };
            }
        }

        public async Task<List<InstagramInsightMetric>> GetAccountInsightsAsync(
            string igUserId,
            string accessToken,
            IEnumerable<string> metrics,
            string period = "day",
            CancellationToken cancellationToken = default)
        {
            var metricList = metrics.Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().ToList();
            if (metricList.Count == 0)
            {
                return [];
            }

            var url =
                $"{igUserId}/insights?metric={Uri.EscapeDataString(string.Join(",", metricList))}" +
                $"&period={Uri.EscapeDataString(period)}" +
                $"&access_token={Uri.EscapeDataString(accessToken)}";

            return await ParseInsightsAsync(url, cancellationToken);
        }

        public async Task<List<InstagramInsightMetric>> GetMediaInsightsAsync(
            string mediaId,
            string accessToken,
            IEnumerable<string> metrics,
            CancellationToken cancellationToken = default)
        {
            var metricList = metrics.Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().ToList();
            if (metricList.Count == 0)
            {
                return [];
            }

            var url =
                $"{mediaId}/insights?metric={Uri.EscapeDataString(string.Join(",", metricList))}" +
                $"&access_token={Uri.EscapeDataString(accessToken)}";

            return await ParseInsightsAsync(url, cancellationToken);
        }

        private async Task<List<InstagramInsightMetric>> ParseInsightsAsync(
            string relativeUrl,
            CancellationToken cancellationToken)
        {
            try
            {
                using var response = await _httpClient.GetAsync(relativeUrl, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Instagram insights failed: {Url} {Status} {Body}",
                        relativeUrl.Split('?')[0],
                        response.StatusCode,
                        body);
                    return [];
                }

                var envelope = JsonSerializer.Deserialize<GraphDataEnvelope<InsightMetricNode>>(body, JsonOptions);
                if (envelope?.Data == null)
                {
                    return [];
                }

                return envelope.Data.Select(MapInsightMetric).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Instagram insights exception for {Url}", relativeUrl.Split('?')[0]);
                return [];
            }
        }

        private static InstagramInsightMetric MapInsightMetric(InsightMetricNode node)
        {
            var values = new List<InstagramInsightValue>();
            foreach (var v in node.Values ?? [])
            {
                values.Add(new InstagramInsightValue
                {
                    Value = ReadInsightNumber(v.Value),
                    EndTimeUtc = ParseInsightEndTime(v.EndTime)
                });
            }

            return new InstagramInsightMetric
            {
                Name = node.Name ?? string.Empty,
                Period = node.Period ?? string.Empty,
                Title = node.Title,
                Description = node.Description,
                Values = values
            };
        }

        private static long ReadInsightNumber(JsonElement? value)
        {
            if (value == null || value.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            {
                return 0;
            }

            var el = value.Value;
            return el.ValueKind switch
            {
                JsonValueKind.Number => el.TryGetInt64(out var n) ? n : (long)el.GetDouble(),
                JsonValueKind.String when long.TryParse(el.GetString(), out var parsed) => parsed,
                // Some breakdown metrics return objects; treat as 0 for dashboard totals.
                _ => 0
            };
        }

        private static DateTime? ParseInsightEndTime(string? endTime)
        {
            if (string.IsNullOrWhiteSpace(endTime))
            {
                return null;
            }

            return DateTime.TryParse(endTime, null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt)
                ? dt.ToUniversalTime()
                : null;
        }

        private async Task<InstagramSendMessageResult> PostFormSimpleAsync(
            string relativeUrl,
            Dictionary<string, string> form,
            CancellationToken cancellationToken)
        {
            try
            {
                using var content = new FormUrlEncodedContent(form);
                using var response = await _httpClient.PostAsync(relativeUrl, content, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Instagram form POST failed: {Url} {Status} {Body}", relativeUrl, response.StatusCode, body);
                    return new InstagramSendMessageResult
                    {
                        Succeeded = false,
                        ErrorMessage = ExtractGraphError(body) ?? $"Request failed ({(int)response.StatusCode})"
                    };
                }

                var parsed = JsonSerializer.Deserialize<IdNode>(body, JsonOptions);
                return new InstagramSendMessageResult
                {
                    Succeeded = true,
                    MessageId = parsed?.Id
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Instagram form POST exception for {Url}", relativeUrl);
                return new InstagramSendMessageResult { Succeeded = false, ErrorMessage = ex.Message };
            }
        }

        private async Task<InstagramContainerResult> PostFormContainerAsync(
            string relativeUrl,
            Dictionary<string, string> form,
            CancellationToken cancellationToken)
        {
            try
            {
                using var content = new FormUrlEncodedContent(form);
                using var response = await _httpClient.PostAsync(relativeUrl, content, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Instagram create container failed: {Status} {Body}", response.StatusCode, body);
                    return new InstagramContainerResult
                    {
                        Succeeded = false,
                        ErrorMessage = ExtractGraphError(body) ?? $"Container create failed ({(int)response.StatusCode})"
                    };
                }

                var parsed = JsonSerializer.Deserialize<IdNode>(body, JsonOptions);
                return new InstagramContainerResult
                {
                    Succeeded = !string.IsNullOrWhiteSpace(parsed?.Id),
                    ContainerId = parsed?.Id,
                    ErrorMessage = string.IsNullOrWhiteSpace(parsed?.Id) ? "Empty container id" : null
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Instagram create container exception");
                return new InstagramContainerResult { Succeeded = false, ErrorMessage = ex.Message };
            }
        }

        private async Task<T?> GetAsync<T>(string relativeUrl, CancellationToken cancellationToken)
        {
            try
            {
                using var response = await _httpClient.GetAsync(relativeUrl, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Graph GET failed: {Url} {Status} {Body}", relativeUrl.Split('?')[0], response.StatusCode, body);
                    return default;
                }

                return JsonSerializer.Deserialize<T>(body, JsonOptions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Graph GET exception for {Url}", relativeUrl.Split('?')[0]);
                return default;
            }
        }

        private static string? ExtractGraphError(string body)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("error", out var error) &&
                    error.TryGetProperty("message", out var message))
                {
                    return message.GetString();
                }
            }
            catch
            {
                // ignore
            }

            return null;
        }

        private sealed class GraphDataEnvelope<T>
        {
            [JsonPropertyName("data")]
            public List<T>? Data { get; set; }
        }

        private sealed class PageNode
        {
            [JsonPropertyName("id")]
            public string? Id { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("access_token")]
            public string? AccessToken { get; set; }

            [JsonPropertyName("instagram_business_account")]
            public IgIdNode? InstagramBusinessAccount { get; set; }
        }

        private sealed class IgIdNode
        {
            [JsonPropertyName("id")]
            public string? Id { get; set; }
        }

        private sealed class IgProfileNode
        {
            [JsonPropertyName("id")]
            public string? Id { get; set; }

            [JsonPropertyName("username")]
            public string? Username { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("profile_picture_url")]
            public string? ProfilePictureUrl { get; set; }

            [JsonPropertyName("profile_pic")]
            public string? ProfilePic { get; set; }
        }

        private sealed class SendMessageResponse
        {
            [JsonPropertyName("message_id")]
            public string? MessageId { get; set; }
        }

        private sealed class IdNode
        {
            [JsonPropertyName("id")]
            public string? Id { get; set; }
        }

        private sealed class ContainerStatusNode
        {
            [JsonPropertyName("id")]
            public string? Id { get; set; }

            [JsonPropertyName("status_code")]
            public string? StatusCode { get; set; }

            [JsonPropertyName("status")]
            public string? Status { get; set; }
        }

        private sealed class PermalinkNode
        {
            [JsonPropertyName("permalink")]
            public string? Permalink { get; set; }
        }

        private sealed class InsightMetricNode
        {
            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("period")]
            public string? Period { get; set; }

            [JsonPropertyName("title")]
            public string? Title { get; set; }

            [JsonPropertyName("description")]
            public string? Description { get; set; }

            [JsonPropertyName("values")]
            public List<InsightValueNode>? Values { get; set; }
        }

        private sealed class InsightValueNode
        {
            [JsonPropertyName("value")]
            public JsonElement? Value { get; set; }

            [JsonPropertyName("end_time")]
            public string? EndTime { get; set; }
        }
    }
}
