using Hydra.Socials.Core.Instagram.Domain;

namespace Hydra.Socials.Core.Instagram.Models
{
    public class InstagramCreatePublishModel
    {
        public InstagramPublishMediaType MediaType { get; set; } = InstagramPublishMediaType.Image;
        public string? Caption { get; set; }
        public List<int> FileIds { get; set; } = [];
        public int? CoverFileId { get; set; }
        public bool ShareToFeed { get; set; } = true;

        /// <summary>
        /// UTC. Null or past = publish as soon as possible.
        /// </summary>
        public DateTime? ScheduledAtUtc { get; set; }
    }

    public class InstagramRescheduleModel
    {
        public int JobId { get; set; }
        public DateTime ScheduledAtUtc { get; set; }
    }

    public class InstagramMediaJobModel
    {
        public int Id { get; set; }
        public InstagramPublishMediaType MediaType { get; set; }
        public string MediaTypeName { get; set; } = string.Empty;
        public InstagramMediaJobStatus Status { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string? Caption { get; set; }
        public List<int> FileIds { get; set; } = [];
        public List<string> PreviewUrls { get; set; } = [];
        public int? CoverFileId { get; set; }
        public bool ShareToFeed { get; set; }
        public DateTime? ScheduledAtUtc { get; set; }
        public DateTime? PublishedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public string? PublishedMediaId { get; set; }
        public string? Permalink { get; set; }
        public string? ErrorMessage { get; set; }
        public int AttemptCount { get; set; }
    }

    public class InstagramRemoteMediaModel
    {
        public string Id { get; set; } = string.Empty;
        public string? Caption { get; set; }
        public string? MediaType { get; set; }
        public string? MediaUrl { get; set; }
        public string? ThumbnailUrl { get; set; }
        public string? Permalink { get; set; }
        public DateTime? TimestampUtc { get; set; }
    }

    public class InstagramPublicFeedModel
    {
        public string? Username { get; set; }
        public List<InstagramRemoteMediaModel> Items { get; set; } = [];
    }
}
