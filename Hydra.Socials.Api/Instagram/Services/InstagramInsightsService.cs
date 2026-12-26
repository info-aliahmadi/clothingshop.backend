using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Socials.Core.Instagram.Domain;
using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models;
using Hydra.Socials.Core.Instagram.Models.Graph;
using Microsoft.EntityFrameworkCore;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramInsightsService : IInstagramInsightsService
    {
        private static readonly string[] AccountMetricCandidates =
        [
            "reach",
            "views",
            "profile_views",
            "accounts_engaged",
            "total_interactions",
            "follower_count",
            "website_clicks"
        ];

        private static readonly string[] MediaMetricCandidates =
        [
            "reach",
            "likes",
            "comments",
            "saved",
            "shares",
            "total_interactions"
        ];

        private readonly IQueryRepository _queryRepository;
        private readonly IInstagramGraphClient _graphClient;
        private readonly InstagramTokenProtector _tokenProtector;

        public InstagramInsightsService(
            IQueryRepository queryRepository,
            IInstagramGraphClient graphClient,
            InstagramTokenProtector tokenProtector)
        {
            _queryRepository = queryRepository;
            _graphClient = graphClient;
            _tokenProtector = tokenProtector;
        }

        public async Task<Result<InstagramInsightsDashboardModel>> GetDashboardAsync(int mediaLimit = 12)
        {
            var result = new Result<InstagramInsightsDashboardModel>();
            var connection = await GetActiveConnectionAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Instagram account is not connected.";
                return result;
            }

            var token = ResolveAccessToken(connection);
            var warnings = new List<string>();
            var dashboard = new InstagramInsightsDashboardModel
            {
                Username = connection.Username,
                GeneratedAtUtc = DateTime.UtcNow
            };

            var accountMetrics = await TryAccountInsightsAsync(connection.InstagramUserId, token, warnings);
            dashboard.AccountMetrics = accountMetrics
                .Select(m => new InstagramMetricSeriesModel
                {
                    Name = m.Name,
                    Period = m.Period,
                    Total = m.Values.Sum(v => v.Value),
                    Points = m.Values.Select(v => new InstagramMetricPointModel
                    {
                        EndTimeUtc = v.EndTimeUtc,
                        Value = v.Value
                    }).ToList()
                })
                .OrderBy(m => m.Name)
                .ToList();

            var capped = Math.Clamp(mediaLimit, 1, 25);
            var media = await _graphClient.GetUserMediaAsync(connection.InstagramUserId, token, capped);
            dashboard.MediaSampleSize = media.Count;

            var top = new List<InstagramTopMediaInsightModel>();
            foreach (var item in media.Where(m => !string.IsNullOrWhiteSpace(m.Id)))
            {
                var insights = await TryMediaInsightsAsync(item.Id!, token);
                var mapped = MapTopMedia(item, insights);
                top.Add(mapped);
            }

            dashboard.TopPosts = top
                .OrderByDescending(x => x.Score)
                .ThenByDescending(x => x.TimestampUtc)
                .ToList();

            dashboard.BestTimes = BuildBestTimes(dashboard.TopPosts);
            dashboard.Warnings = warnings;

            if (dashboard.AccountMetrics.Count == 0 && dashboard.TopPosts.All(p => p.Score == 0))
            {
                warnings.Add(
                    "No insight metrics returned. Reconnect Instagram after granting instagram_manage_insights, and ensure the Meta app has insights permission.");
                dashboard.Warnings = warnings;
            }

            result.Data = dashboard;
            return result;
        }

        private async Task<List<InstagramInsightMetric>> TryAccountInsightsAsync(
            string igUserId,
            string token,
            List<string> warnings)
        {
            // Prefer a full batch; if Meta rejects mixed metrics, fall back one-by-one.
            var batch = await _graphClient.GetAccountInsightsAsync(igUserId, token, AccountMetricCandidates, "day");
            if (batch.Count > 0)
            {
                return batch;
            }

            var collected = new List<InstagramInsightMetric>();
            foreach (var metric in AccountMetricCandidates)
            {
                var single = await _graphClient.GetAccountInsightsAsync(igUserId, token, [metric], "day");
                if (single.Count > 0)
                {
                    collected.AddRange(single);
                }
            }

            if (collected.Count == 0)
            {
                warnings.Add("Account-level insights were unavailable for this account/app.");
            }

            return collected;
        }

        private async Task<List<InstagramInsightMetric>> TryMediaInsightsAsync(string mediaId, string token)
        {
            var batch = await _graphClient.GetMediaInsightsAsync(mediaId, token, MediaMetricCandidates);
            if (batch.Count > 0)
            {
                return batch;
            }

            var collected = new List<InstagramInsightMetric>();
            foreach (var metric in MediaMetricCandidates)
            {
                var single = await _graphClient.GetMediaInsightsAsync(mediaId, token, [metric]);
                if (single.Count > 0)
                {
                    collected.AddRange(single);
                }
            }

            return collected;
        }

        private static InstagramTopMediaInsightModel MapTopMedia(
            InstagramRemoteMediaItem item,
            List<InstagramInsightMetric> insights)
        {
            long Metric(string name) =>
                insights.FirstOrDefault(i => string.Equals(i.Name, name, StringComparison.OrdinalIgnoreCase))
                    ?.Values.Sum(v => v.Value) ?? 0;

            var reach = Metric("reach");
            var likes = Metric("likes");
            var comments = Metric("comments");
            var saved = Metric("saved");
            var shares = Metric("shares");
            var totalInteractions = Metric("total_interactions");
            if (totalInteractions == 0)
            {
                totalInteractions = likes + comments + saved + shares;
            }

            DateTime? ts = null;
            if (!string.IsNullOrWhiteSpace(item.Timestamp) &&
                DateTime.TryParse(item.Timestamp, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed))
            {
                ts = parsed.ToUniversalTime();
            }

            return new InstagramTopMediaInsightModel
            {
                MediaId = item.Id ?? string.Empty,
                Caption = item.Caption,
                MediaType = item.MediaType,
                MediaUrl = item.MediaUrl,
                ThumbnailUrl = item.ThumbnailUrl,
                Permalink = item.Permalink,
                TimestampUtc = ts,
                Reach = reach,
                Likes = likes,
                Comments = comments,
                Saved = saved,
                Shares = shares,
                TotalInteractions = totalInteractions,
                Score = Math.Max(totalInteractions, reach)
            };
        }

        private static List<InstagramBestTimeBucketModel> BuildBestTimes(List<InstagramTopMediaInsightModel> posts)
        {
            var scored = posts
                .Where(p => p.TimestampUtc.HasValue && p.Score > 0)
                .GroupBy(p => new
                {
                    Day = (int)p.TimestampUtc!.Value.DayOfWeek,
                    Hour = p.TimestampUtc.Value.Hour
                })
                .Select(g => new InstagramBestTimeBucketModel
                {
                    DayOfWeek = g.Key.Day,
                    DayOfWeekName = ((DayOfWeek)g.Key.Day).ToString(),
                    HourUtc = g.Key.Hour,
                    PostCount = g.Count(),
                    TotalScore = g.Sum(x => x.Score),
                    AverageScore = g.Average(x => (double)x.Score)
                })
                .OrderByDescending(x => x.AverageScore)
                .ThenByDescending(x => x.PostCount)
                .Take(8)
                .ToList();

            return scored;
        }

        private string ResolveAccessToken(InstagramConnection connection)
        {
            if (!string.IsNullOrWhiteSpace(connection.EncryptedPageAccessToken))
            {
                return _tokenProtector.Unprotect(connection.EncryptedPageAccessToken);
            }

            return _tokenProtector.Unprotect(connection.EncryptedAccessToken);
        }

        private async Task<InstagramConnection?> GetActiveConnectionAsync() =>
            await _queryRepository.Table<InstagramConnection>()
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.ConnectedAtUtc)
                .FirstOrDefaultAsync();
    }
}
