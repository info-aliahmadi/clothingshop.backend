namespace Hydra.Socials.Core.Instagram.Models
{
    public class InstagramInsightsDashboardModel
    {
        public string? Username { get; set; }
        public int MediaSampleSize { get; set; }
        public List<InstagramMetricSeriesModel> AccountMetrics { get; set; } = [];
        public List<InstagramTopMediaInsightModel> TopPosts { get; set; } = [];
        public List<InstagramBestTimeBucketModel> BestTimes { get; set; } = [];
        public List<string> Warnings { get; set; } = [];
        public DateTime GeneratedAtUtc { get; set; }
    }

    public class InstagramMetricSeriesModel
    {
        public string Name { get; set; } = string.Empty;
        public string Period { get; set; } = string.Empty;
        public long Total { get; set; }
        public List<InstagramMetricPointModel> Points { get; set; } = [];
    }

    public class InstagramMetricPointModel
    {
        public DateTime? EndTimeUtc { get; set; }
        public long Value { get; set; }
    }

    public class InstagramTopMediaInsightModel
    {
        public string MediaId { get; set; } = string.Empty;
        public string? Caption { get; set; }
        public string? MediaType { get; set; }
        public string? MediaUrl { get; set; }
        public string? ThumbnailUrl { get; set; }
        public string? Permalink { get; set; }
        public DateTime? TimestampUtc { get; set; }
        public long Reach { get; set; }
        public long Likes { get; set; }
        public long Comments { get; set; }
        public long Saved { get; set; }
        public long Shares { get; set; }
        public long TotalInteractions { get; set; }
        public long Score { get; set; }
    }

    public class InstagramBestTimeBucketModel
    {
        /// <summary>0 = Sunday … 6 = Saturday (DateTime.DayOfWeek).</summary>
        public int DayOfWeek { get; set; }
        public string DayOfWeekName { get; set; } = string.Empty;
        public int HourUtc { get; set; }
        public int PostCount { get; set; }
        public long TotalScore { get; set; }
        public double AverageScore { get; set; }
    }
}
