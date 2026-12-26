using System.Security.Claims;
using Hydra.Common.Core.Interfaces;
using Hydra.Common.Core.Models;
using Hydra.Kernel.GeneralModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Common.Api.Handler
{
    /// <summary>
    /// Minimal API endpoints handler for database backup and schedule operations.
    /// </summary>
    public static class DatabaseBackupHandler
    {
        public static async Task<IResult> GetBackups(IDatabaseBackupService backupService)
        {
            var result = await backupService.GetBackupsAsync();
            return Results.Ok(result);
        }

        public static async Task<IResult> CreateBackup(
            ClaimsPrincipal user,
            IDatabaseBackupService backupService,
            CancellationToken cancellationToken)
        {
            string creatorName = user.Identity?.Name
                ?? user.FindFirst(ClaimTypes.Name)?.Value
                ?? user.FindFirst(ClaimTypes.Email)?.Value
                ?? "Admin";

            var result = await backupService.CreateBackupAsync(creatorName, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> DeleteBackup(
            [FromBody] DeleteDatabaseBackupRequest request,
            IDatabaseBackupService backupService)
        {
            var id = request?.GetIdString();
            if (string.IsNullOrWhiteSpace(id))
            {
                return Results.BadRequest(new Result<bool>
                {
                    Status = ResultStatusEnum.InvalidValidation,
                    Message = "Backup id is required.",
                    Data = false
                });
            }

            var result = await backupService.DeleteBackupAsync(id);
            return Results.Ok(result);
        }

        public static async Task<IResult> DownloadBackup(
            [FromQuery] string id,
            IDatabaseBackupService backupService)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return Results.BadRequest(new Result<string>
                {
                    Status = ResultStatusEnum.InvalidValidation,
                    Message = "Backup id is required."
                });
            }

            var (succeeded, error, stream, fileName, contentType) = await backupService.GetBackupStreamAsync(id);
            if (!succeeded || stream == null)
            {
                return Results.NotFound(new Result<string>
                {
                    Status = ResultStatusEnum.NotFound,
                    Message = error ?? "Backup not found."
                });
            }

            return Results.File(
                stream,
                contentType: contentType ?? "application/octet-stream",
                fileDownloadName: fileName,
                enableRangeProcessing: true);
        }

        public static async Task<IResult> GetSchedule(IDatabaseBackupService backupService)
        {
            var result = await backupService.GetScheduleAsync();
            return Results.Ok(result);
        }

        public static async Task<IResult> UpdateSchedule(
            [FromBody] DatabaseBackupScheduleModel model,
            IDatabaseBackupService backupService)
        {
            var result = await backupService.UpdateScheduleAsync(model);
            return Results.Ok(result);
        }
    }
}
