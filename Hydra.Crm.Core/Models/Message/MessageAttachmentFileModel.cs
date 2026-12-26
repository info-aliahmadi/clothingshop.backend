namespace Hydra.Crm.Core.Models.Message
{
    /// <summary>
    /// Lightweight file info for message attachments (storefront-safe).
    /// </summary>
    public class MessageAttachmentFileModel
    {
        public int Id { get; set; }

        public string FileName { get; set; } = string.Empty;

        public string Directory { get; set; } = string.Empty;

        public string Extension { get; set; } = string.Empty;

        public long Size { get; set; }

        public string? Thumbnail { get; set; }

        public string FullPath => $"/{Directory}/{FileName}";

        public string? ThumbnailFullPath =>
            Thumbnail != null ? $"/{Directory}/{Thumbnail}" : null;
    }
}
