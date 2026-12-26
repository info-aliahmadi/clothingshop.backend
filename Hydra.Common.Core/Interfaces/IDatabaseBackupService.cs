using Hydra.Common.Core.Models;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Common.Core.Interfaces
{
    /// <summary>
    /// Service for managing database backups and automated recurring backup schedules.
    /// </summary>
    public interface IDatabaseBackupService
    {
        Task<Result<List<DatabaseBackupModel>>> GetBackupsAsync();
        Task<Result<DatabaseBackupModel>> CreateBackupAsync(string? creatorName = null, CancellationToken cancellationToken = default);
        Task<Result<bool>> DeleteBackupAsync(string id);
        Task<(bool Succeeded, string? Error, Stream? Stream, string? FileName, string? ContentType)> GetBackupStreamAsync(string id);

        Task<Result<DatabaseBackupScheduleModel>> GetScheduleAsync();
        Task<Result<DatabaseBackupScheduleModel>> UpdateScheduleAsync(DatabaseBackupScheduleModel model);
        Task ExecuteScheduledBackupAsync(CancellationToken cancellationToken = default);
    }
}
