namespace Hydra.Common.Core.Models
{
    /// <summary>
    /// Represents metadata of a database backup artifact.
    /// </summary>
    public class DatabaseBackupModel
    {
        public string Id { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? DownloadUrl { get; set; }
        public string? CreatorName { get; set; }
    }
}
