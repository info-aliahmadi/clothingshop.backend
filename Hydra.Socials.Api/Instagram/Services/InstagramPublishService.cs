using System.Text.Json;
using Hangfire;
using Hydra.FileStorage.Core.Domain;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Socials.Core.Instagram.Configuration;
using Hydra.Socials.Core.Instagram.Domain;
using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramPublishService : IInstagramPublishService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IInstagramGraphClient _graphClient;
        private readonly InstagramTokenProtector _tokenProtector;
        private readonly InstagramOptions _options;
        private readonly IConfiguration _configuration;
        private readonly IBackgroundJobClient _backgroundJobs;
        private readonly ILogger<InstagramPublishService> _logger;

        public InstagramPublishService(
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IInstagramGraphClient graphClient,
            InstagramTokenProtector tokenProtector,
            IOptions<InstagramOptions> options,
            IConfiguration configuration,
            IBackgroundJobClient backgroundJobs,
            ILogger<InstagramPublishService> logger)
        {
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _graphClient = graphClient;
            _tokenProtector = tokenProtector;
            _options = options.Value;
            _configuration = configuration;
            _backgroundJobs = backgroundJobs;
            _logger = logger;
        }

        public async Task<Result<InstagramMediaJobModel>> CreateAsync(int adminUserId, InstagramCreatePublishModel model)
        {
            var result = new Result<InstagramMediaJobModel>();
            var connection = await GetActiveConnectionTrackedAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Instagram account is not connected.";
                return result;
            }

            if (string.IsNullOrWhiteSpace(ResolvePublicMediaBaseUrl()))
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = "PublicMediaBaseUrl is not configured. Instagram must fetch media over public HTTPS.";
                return result;
            }

            var validation = ValidateCreateModel(model);
            if (validation != null)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = validation;
                return result;
            }

            var fileIds = model.FileIds.Where(id => id > 0).Distinct().ToList();
            var filesExist = await _queryRepository.Table<FileUpload>()
                .AsNoTracking()
                .CountAsync(f => fileIds.Contains(f.Id));
            if (filesExist != fileIds.Count)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "One or more media files were not found.";
                return result;
            }

            var now = DateTime.UtcNow;
            var scheduledAt = model.ScheduledAtUtc?.ToUniversalTime();
            var isFuture = scheduledAt.HasValue && scheduledAt.Value > now.AddMinutes(1);

            var job = new InstagramMediaJob
            {
                ConnectionId = connection.Id,
                MediaType = model.MediaType,
                Status = isFuture ? InstagramMediaJobStatus.Scheduled : InstagramMediaJobStatus.Queued,
                Caption = Truncate(model.Caption?.Trim(), 2200),
                FileIdsJson = JsonSerializer.Serialize(fileIds),
                CoverFileId = model.CoverFileId,
                ShareToFeed = model.ShareToFeed,
                ScheduledAtUtc = isFuture ? scheduledAt : null,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
                CreatedByUserId = adminUserId
            };

            await _commandRepository.InsertAsync(job);
            await _commandRepository.SaveChangesAsync();

            if (!isFuture)
            {
                var hangfireId = _backgroundJobs.Enqueue<InstagramPublishJobs>(x => x.PublishJob(job.Id));
                job.HangfireJobId = hangfireId;
                job.UpdatedAtUtc = DateTime.UtcNow;
                await _commandRepository.SaveChangesAsync();
            }

            result.Data = await MapJobAsync(job);
            return result;
        }

        public async Task<Result<List<InstagramMediaJobModel>>> GetJobsAsync(string? statusFilter = null)
        {
            var result = new Result<List<InstagramMediaJobModel>>();
            var connection = await GetActiveConnectionAsync();
            if (connection == null)
            {
                result.Data = [];
                return result;
            }

            var query = _queryRepository.Table<InstagramMediaJob>()
                .AsNoTracking()
                .Where(x => x.ConnectionId == connection.Id);

            if (!string.IsNullOrWhiteSpace(statusFilter) &&
                Enum.TryParse<InstagramMediaJobStatus>(statusFilter, true, out var status))
            {
                query = query.Where(x => x.Status == status);
            }

            var jobs = await query.OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync();
            var mapped = new List<InstagramMediaJobModel>();
            foreach (var job in jobs)
            {
                mapped.Add(await MapJobAsync(job));
            }

            result.Data = mapped;
            return result;
        }

        public async Task<Result<InstagramMediaJobModel>> GetJobByIdAsync(int jobId)
        {
            var result = new Result<InstagramMediaJobModel>();
            var job = await _queryRepository.Table<InstagramMediaJob>()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == jobId);
            if (job == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                return result;
            }

            result.Data = await MapJobAsync(job);
            return result;
        }

        public async Task<Result> CancelAsync(int jobId)
        {
            var result = new Result();
            var job = await _queryRepository.Table<InstagramMediaJob>()
                .FirstOrDefaultAsync(x => x.Id == jobId);
            if (job == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                return result;
            }

            if (job.Status is InstagramMediaJobStatus.Published or InstagramMediaJobStatus.Processing)
            {
                result.Status = ResultStatusEnum.IsNotAllowed;
                result.Message = "Cannot cancel a published or in-progress job.";
                return result;
            }

            if (!string.IsNullOrWhiteSpace(job.HangfireJobId))
            {
                try { _backgroundJobs.Delete(job.HangfireJobId); } catch { /* ignore */ }
            }

            job.Status = InstagramMediaJobStatus.Cancelled;
            job.UpdatedAtUtc = DateTime.UtcNow;
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result<InstagramMediaJobModel>> RescheduleAsync(InstagramRescheduleModel model)
        {
            var result = new Result<InstagramMediaJobModel>();
            var job = await _queryRepository.Table<InstagramMediaJob>()
                .FirstOrDefaultAsync(x => x.Id == model.JobId);
            if (job == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                return result;
            }

            if (job.Status is not (InstagramMediaJobStatus.Scheduled or InstagramMediaJobStatus.Failed or InstagramMediaJobStatus.Cancelled or InstagramMediaJobStatus.Queued))
            {
                result.Status = ResultStatusEnum.IsNotAllowed;
                result.Message = "Only scheduled, queued, failed, or cancelled jobs can be rescheduled.";
                return result;
            }

            var when = model.ScheduledAtUtc.ToUniversalTime();
            if (when <= DateTime.UtcNow.AddMinutes(1))
            {
                job.Status = InstagramMediaJobStatus.Queued;
                job.ScheduledAtUtc = null;
                job.ErrorMessage = null;
                job.UpdatedAtUtc = DateTime.UtcNow;
                await _commandRepository.SaveChangesAsync();
                var hangfireId = _backgroundJobs.Enqueue<InstagramPublishJobs>(x => x.PublishJob(job.Id));
                job.HangfireJobId = hangfireId;
                await _commandRepository.SaveChangesAsync();
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(job.HangfireJobId))
                {
                    try { _backgroundJobs.Delete(job.HangfireJobId); } catch { /* ignore */ }
                }

                job.Status = InstagramMediaJobStatus.Scheduled;
                job.ScheduledAtUtc = when;
                job.ErrorMessage = null;
                job.HangfireJobId = null;
                job.UpdatedAtUtc = DateTime.UtcNow;
                await _commandRepository.SaveChangesAsync();
            }

            result.Data = await MapJobAsync(job);
            return result;
        }

        public async Task<Result<List<InstagramRemoteMediaModel>>> GetRemoteMediaAsync(int limit = 25)
        {
            var result = new Result<List<InstagramRemoteMediaModel>>();
            var connection = await GetActiveConnectionAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Instagram account is not connected.";
                result.Data = [];
                return result;
            }

            result.Data = await FetchRemoteMediaAsync(connection, limit);
            return result;
        }

        public async Task<Result<InstagramPublicFeedModel>> GetPublicFeedAsync(int limit = 4)
        {
            var result = new Result<InstagramPublicFeedModel>
            {
                Data = new InstagramPublicFeedModel()
            };

            var connection = await GetActiveConnectionAsync();
            if (connection == null)
            {
                return result;
            }

            var capped = Math.Clamp(limit, 1, 12);
            result.Data.Username = connection.Username;
            result.Data.Items = await FetchRemoteMediaAsync(connection, capped);
            return result;
        }

        private async Task<List<InstagramRemoteMediaModel>> FetchRemoteMediaAsync(
            InstagramConnection connection,
            int limit)
        {
            var token = ResolveAccessToken(connection);
            var items = await _graphClient.GetUserMediaAsync(connection.InstagramUserId, token, limit);
            return items.Select(x =>
            {
                DateTime? ts = null;
                if (!string.IsNullOrWhiteSpace(x.Timestamp) &&
                    DateTime.TryParse(x.Timestamp, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed))
                {
                    ts = parsed.ToUniversalTime();
                }

                return new InstagramRemoteMediaModel
                {
                    Id = x.Id ?? string.Empty,
                    Caption = x.Caption,
                    MediaType = x.MediaType,
                    MediaUrl = x.MediaUrl,
                    ThumbnailUrl = x.ThumbnailUrl,
                    Permalink = x.Permalink,
                    TimestampUtc = ts
                };
            }).ToList();
        }

        public async Task ProcessDueJobsAsync()
        {
            var now = DateTime.UtcNow;
            var dueIds = await _queryRepository.Table<InstagramMediaJob>()
                .AsNoTracking()
                .Where(x => x.Status == InstagramMediaJobStatus.Scheduled
                            && x.ScheduledAtUtc != null
                            && x.ScheduledAtUtc <= now)
                .OrderBy(x => x.ScheduledAtUtc)
                .Select(x => x.Id)
                .Take(20)
                .ToListAsync();

            foreach (var id in dueIds)
            {
                var job = await _queryRepository.Table<InstagramMediaJob>().FirstOrDefaultAsync(x => x.Id == id);
                if (job == null || job.Status != InstagramMediaJobStatus.Scheduled)
                {
                    continue;
                }

                job.Status = InstagramMediaJobStatus.Queued;
                job.UpdatedAtUtc = DateTime.UtcNow;
                await _commandRepository.SaveChangesAsync();
                var hangfireId = _backgroundJobs.Enqueue<InstagramPublishJobs>(x => x.PublishJob(id));
                job.HangfireJobId = hangfireId;
                await _commandRepository.SaveChangesAsync();
            }
        }

        public async Task PublishJobAsync(int jobId)
        {
            var job = await _queryRepository.Table<InstagramMediaJob>()
                .Include(x => x.Connection)
                .FirstOrDefaultAsync(x => x.Id == jobId);

            if (job == null)
            {
                return;
            }

            if (job.Status is InstagramMediaJobStatus.Published or InstagramMediaJobStatus.Cancelled)
            {
                return;
            }

            if (job.Connection == null || !job.Connection.IsActive)
            {
                await FailAsync(job, "Instagram connection is inactive.");
                return;
            }

            job.Status = InstagramMediaJobStatus.Processing;
            job.AttemptCount += 1;
            job.ErrorMessage = null;
            job.UpdatedAtUtc = DateTime.UtcNow;
            await _commandRepository.SaveChangesAsync();

            try
            {
                var fileIds = DeserializeFileIds(job.FileIdsJson);
                var files = await _queryRepository.Table<FileUpload>()
                    .AsNoTracking()
                    .Where(f => fileIds.Contains(f.Id))
                    .ToListAsync();

                var orderedFiles = fileIds
                    .Select(id => files.FirstOrDefault(f => f.Id == id))
                    .Where(f => f != null)
                    .Cast<FileUpload>()
                    .ToList();

                if (orderedFiles.Count == 0)
                {
                    await FailAsync(job, "Media files missing.");
                    return;
                }

                var token = ResolveAccessToken(job.Connection);
                var igUserId = job.Connection.InstagramUserId;
                string? containerId;

                switch (job.MediaType)
                {
                    case InstagramPublishMediaType.Image:
                    {
                        var url = BuildPublicUrl(orderedFiles[0]);
                        var created = await _graphClient.CreateImageContainerAsync(
                            igUserId, token, url, job.Caption, false);
                        if (!created.Succeeded || string.IsNullOrWhiteSpace(created.ContainerId))
                        {
                            await FailAsync(job, created.ErrorMessage ?? "Failed to create image container.");
                            return;
                        }

                        containerId = created.ContainerId;
                        break;
                    }
                    case InstagramPublishMediaType.Reel:
                    {
                        var video = orderedFiles[0];
                        var videoUrl = BuildPublicUrl(video);
                        string? coverUrl = null;
                        if (job.CoverFileId.HasValue)
                        {
                            var cover = await _queryRepository.Table<FileUpload>()
                                .AsNoTracking()
                                .FirstOrDefaultAsync(f => f.Id == job.CoverFileId.Value);
                            if (cover != null)
                            {
                                coverUrl = BuildPublicUrl(cover);
                            }
                        }

                        var created = await _graphClient.CreateVideoContainerAsync(
                            igUserId, token, videoUrl, job.Caption, false, coverUrl, job.ShareToFeed, isReel: true);
                        if (!created.Succeeded || string.IsNullOrWhiteSpace(created.ContainerId))
                        {
                            await FailAsync(job, created.ErrorMessage ?? "Failed to create reel container.");
                            return;
                        }

                        containerId = created.ContainerId;
                        break;
                    }
                    case InstagramPublishMediaType.Carousel:
                    {
                        var childIds = new List<string>();
                        foreach (var file in orderedFiles)
                        {
                            var url = BuildPublicUrl(file);
                            var isVideo = IsVideoExtension(file.Extension);
                            var child = isVideo
                                ? await _graphClient.CreateVideoContainerAsync(
                                    igUserId, token, url, null, true, null, false, isReel: false)
                                : await _graphClient.CreateImageContainerAsync(
                                    igUserId, token, url, null, true);

                            if (!child.Succeeded || string.IsNullOrWhiteSpace(child.ContainerId))
                            {
                                await FailAsync(job, child.ErrorMessage ?? "Failed to create carousel item.");
                                return;
                            }

                            childIds.Add(child.ContainerId);
                        }

                        var carousel = await _graphClient.CreateCarouselContainerAsync(
                            igUserId, token, childIds, job.Caption);
                        if (!carousel.Succeeded || string.IsNullOrWhiteSpace(carousel.ContainerId))
                        {
                            await FailAsync(job, carousel.ErrorMessage ?? "Failed to create carousel container.");
                            return;
                        }

                        containerId = carousel.ContainerId;
                        break;
                    }
                    default:
                        await FailAsync(job, "Unsupported media type.");
                        return;
                }

                job.ContainerId = containerId;
                job.UpdatedAtUtc = DateTime.UtcNow;
                await _commandRepository.SaveChangesAsync();

                var ready = await WaitForContainerAsync(containerId, token);
                if (!ready.ok)
                {
                    await FailAsync(job, ready.error ?? "Media container processing failed.");
                    return;
                }

                var published = await _graphClient.PublishContainerAsync(igUserId, token, containerId);
                if (!published.Succeeded || string.IsNullOrWhiteSpace(published.MediaId))
                {
                    await FailAsync(job, published.ErrorMessage ?? "Publish failed.");
                    return;
                }

                job.PublishedMediaId = published.MediaId;
                job.Permalink = await _graphClient.GetMediaPermalinkAsync(published.MediaId, token);
                job.Status = InstagramMediaJobStatus.Published;
                job.PublishedAtUtc = DateTime.UtcNow;
                job.UpdatedAtUtc = DateTime.UtcNow;
                job.ErrorMessage = null;
                await _commandRepository.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Instagram publish job {JobId} failed", jobId);
                await FailAsync(job, ex.Message);
            }
        }

        private async Task<(bool ok, string? error)> WaitForContainerAsync(string containerId, string token)
        {
            var timeout = TimeSpan.FromSeconds(Math.Max(30, _options.ContainerPollTimeoutSeconds));
            var interval = TimeSpan.FromSeconds(Math.Max(2, _options.ContainerPollIntervalSeconds));
            var deadline = DateTime.UtcNow.Add(timeout);
            var nullStatusCount = 0;

            while (DateTime.UtcNow < deadline)
            {
                var status = await _graphClient.GetContainerStatusAsync(containerId, token);
                var code = status?.StatusCode?.ToUpperInvariant();
                if (code is "FINISHED" or "PUBLISHED")
                {
                    return (true, null);
                }

                if (code is "ERROR" or "EXPIRED")
                {
                    return (false, status?.Status ?? $"Container status: {code}");
                }

                if (string.IsNullOrWhiteSpace(code))
                {
                    nullStatusCount++;
                    // Image containers often have no status_code; proceed after a couple of empty polls.
                    if (nullStatusCount >= 2)
                    {
                        return (true, null);
                    }
                }

                await Task.Delay(interval);
            }

            var last = await _graphClient.GetContainerStatusAsync(containerId, token);
            if (last?.StatusCode?.Equals("FINISHED", StringComparison.OrdinalIgnoreCase) == true ||
                string.IsNullOrWhiteSpace(last?.StatusCode))
            {
                return (true, null);
            }

            return (false, "Timed out waiting for Instagram media processing.");
        }

        private async Task FailAsync(InstagramMediaJob job, string message)
        {
            job.Status = InstagramMediaJobStatus.Failed;
            job.ErrorMessage = Truncate(message, 2000);
            job.UpdatedAtUtc = DateTime.UtcNow;
            await _commandRepository.SaveChangesAsync();
        }

        private static string? ValidateCreateModel(InstagramCreatePublishModel model)
        {
            var fileIds = model.FileIds?.Where(id => id > 0).ToList() ?? [];
            if (fileIds.Count == 0)
            {
                return "At least one media file is required.";
            }

            return model.MediaType switch
            {
                InstagramPublishMediaType.Image when fileIds.Count != 1 =>
                    "Image posts require exactly one file.",
                InstagramPublishMediaType.Reel when fileIds.Count != 1 =>
                    "Reels require exactly one video file.",
                InstagramPublishMediaType.Carousel when fileIds.Count is < 2 or > 10 =>
                    "Carousels require between 2 and 10 files.",
                _ => null
            };
        }

        private string ResolvePublicMediaBaseUrl()
        {
            if (!string.IsNullOrWhiteSpace(_options.PublicMediaBaseUrl))
            {
                return _options.PublicMediaBaseUrl.TrimEnd('/');
            }

            // Prefer RedirectUri host (usually the public API)
            if (!string.IsNullOrWhiteSpace(_options.RedirectUri) &&
                Uri.TryCreate(_options.RedirectUri, UriKind.Absolute, out var redirect))
            {
                return $"{redirect.Scheme}://{redirect.Authority}";
            }

            var auth = _configuration["Authentication:Schemes:Bearer:Authority"];
            return string.IsNullOrWhiteSpace(auth) ? string.Empty : auth.TrimEnd('/');
        }

        private string BuildPublicUrl(FileUpload file)
        {
            var relative = $"/{file.Directory.Trim('/')}/{file.FileName.TrimStart('/')}";
            return ResolvePublicMediaBaseUrl() + relative;
        }

        private static bool IsVideoExtension(string? extension)
        {
            if (string.IsNullOrWhiteSpace(extension))
            {
                return false;
            }

            var ext = extension.StartsWith('.') ? extension.ToLowerInvariant() : "." + extension.ToLowerInvariant();
            return ext is ".mp4" or ".mov" or ".avi" or ".mkv" or ".webm" or ".m4v";
        }

        private string ResolveAccessToken(InstagramConnection connection)
        {
            if (!string.IsNullOrWhiteSpace(connection.EncryptedPageAccessToken))
            {
                return _tokenProtector.Unprotect(connection.EncryptedPageAccessToken);
            }

            return _tokenProtector.Unprotect(connection.EncryptedAccessToken);
        }

        private async Task<InstagramConnection?> GetActiveConnectionAsync() =>
            await _queryRepository.Table<InstagramConnection>()
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.ConnectedAtUtc)
                .FirstOrDefaultAsync();

        private async Task<InstagramConnection?> GetActiveConnectionTrackedAsync() =>
            await _queryRepository.Table<InstagramConnection>()
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.ConnectedAtUtc)
                .FirstOrDefaultAsync();

        private async Task<InstagramMediaJobModel> MapJobAsync(InstagramMediaJob job)
        {
            var fileIds = DeserializeFileIds(job.FileIdsJson);
            var previewUrls = new List<string>();
            if (fileIds.Count > 0)
            {
                var files = await _queryRepository.Table<FileUpload>()
                    .AsNoTracking()
                    .Where(f => fileIds.Contains(f.Id))
                    .ToListAsync();
                foreach (var id in fileIds)
                {
                    var file = files.FirstOrDefault(f => f.Id == id);
                    if (file != null)
                    {
                        previewUrls.Add(BuildPublicUrl(file));
                    }
                }
            }

            return new InstagramMediaJobModel
            {
                Id = job.Id,
                MediaType = job.MediaType,
                MediaTypeName = job.MediaType.ToString(),
                Status = job.Status,
                StatusName = job.Status.ToString(),
                Caption = job.Caption,
                FileIds = fileIds,
                PreviewUrls = previewUrls,
                CoverFileId = job.CoverFileId,
                ShareToFeed = job.ShareToFeed,
                ScheduledAtUtc = job.ScheduledAtUtc,
                PublishedAtUtc = job.PublishedAtUtc,
                CreatedAtUtc = job.CreatedAtUtc,
                PublishedMediaId = job.PublishedMediaId,
                Permalink = job.Permalink,
                ErrorMessage = job.ErrorMessage,
                AttemptCount = job.AttemptCount
            };
        }

        private static List<int> DeserializeFileIds(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<List<int>>(json) ?? [];
            }
            catch
            {
                return [];
            }
        }

        private static string? Truncate(string? value, int max) =>
            string.IsNullOrEmpty(value) ? value : value.Length <= max ? value : value[..max];
    }
}
