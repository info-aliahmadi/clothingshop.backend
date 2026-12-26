namespace Hydra.Infrastructure.Security.RateLimiting
{
    public class RateLimitingSettings
    {
        public const string SectionName = "RateLimitingSettings";

        public bool IsEnabled { get; set; } = true;

        public AiGiftFinderRateLimitOptions AiGiftFinder { get; set; } = new();
    }

    public class AiGiftFinderRateLimitOptions
    {
        /// <summary>
        /// Maximum number of requests allowed within the window for anonymous users.
        /// </summary>
        public int PermitLimit { get; set; } = 5;

        /// <summary>
        /// Sliding window duration in minutes.
        /// </summary>
        public int WindowMinutes { get; set; } = 5;

        /// <summary>
        /// Number of segments per sliding window (granularity).
        /// </summary>
        public int SegmentsPerWindow { get; set; } = 5;

        /// <summary>
        /// Queue limit when permit limit is exhausted (0 = reject immediately).
        /// </summary>
        public int QueueLimit { get; set; } = 0;

        /// <summary>
        /// Higher permit limit for authenticated users.
        /// </summary>
        public int AuthenticatedPermitLimit { get; set; } = 20;

        /// <summary>
        /// Maximum concurrent requests actively running the AI pipeline across the system.
        /// </summary>
        public int MaxConcurrentRequests { get; set; } = 3;
    }
}
