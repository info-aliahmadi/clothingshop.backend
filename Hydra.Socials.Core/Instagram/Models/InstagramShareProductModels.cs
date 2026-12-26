namespace Hydra.Socials.Core.Instagram.Models
{
    public class InstagramProductShareDraftModel
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Caption { get; set; } = string.Empty;
        public int? ImagePreviewId { get; set; }
        public List<int> FileIds { get; set; } = [];
        public string? ProductUrl { get; set; }
        public bool Published { get; set; }
    }

    public class InstagramShareProductModel
    {
        public int ProductId { get; set; }
        public string? Caption { get; set; }
        public DateTime? ScheduledAtUtc { get; set; }
    }
}
