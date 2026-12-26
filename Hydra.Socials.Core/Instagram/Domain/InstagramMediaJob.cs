using Hydra.Kernel.Data;

namespace Hydra.Socials.Core.Instagram.Domain
{
    public class InstagramMediaJob : BaseEntity<int>
    {
        public int ConnectionId { get; set; }
        public InstagramConnection Connection { get; set; } = null!;

        public InstagramPublishMediaType MediaType { get; set; }
        public InstagramMediaJobStatus Status { get; set; }

        public string? Caption { get; set; }

        /// <summary>
        /// JSON array of FileStorage file ids, ordered for carousel.
        /// </summary>
        public string FileIdsJson { get; set; } = "[]";

        public int? CoverFileId { get; set; }
        public bool ShareToFeed { get; set; } = true;

        public DateTime? ScheduledAtUtc { get; set; }
        public DateTime? PublishedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
        public int CreatedByUserId { get; set; }

        public string? ContainerId { get; set; }
        public string? PublishedMediaId { get; set; }
        public string? Permalink { get; set; }
        public string? ErrorMessage { get; set; }
        public int AttemptCount { get; set; }
        public string? HangfireJobId { get; set; }
    }

    public enum InstagramPublishMediaType
    {
        Image = 0,
        Carousel = 1,
        Reel = 2
    }

    public enum InstagramMediaJobStatus
    {
        Draft = 0,
        Scheduled = 1,
        Queued = 2,
        Processing = 3,
        Published = 4,
        Failed = 5,
        Cancelled = 6
    }
}
