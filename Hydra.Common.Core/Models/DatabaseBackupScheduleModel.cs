namespace Hydra.Common.Core.Models
{
    /// <summary>
    /// Frequency interval (in days) for automated recurring database backups.
    /// </summary>
    public enum BackupScheduleInterval
    {
        Daily = 1,
        Every3Days = 3,
        Weekly = 7,
        Monthly = 30
    }

    /// <summary>
    /// Configuration model for automatic database backup scheduling.
    /// </summary>
    public class DatabaseBackupScheduleModel
    {
        public bool IsEnabled { get; set; } = false;
        public BackupScheduleInterval Interval { get; set; } = BackupScheduleInterval.Daily;
        public DateTime? LastRunUtc { get; set; }
        public DateTime? NextRunUtc { get; set; }
    }
}
