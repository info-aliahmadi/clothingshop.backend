using Hydra.Auth.Domain;
using Hydra.Crm.Core.Domain.Notification;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Kernel.Extension;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hydra.Crm.Api.Services
{
    public class NotificationActivityService : INotificationActivityService
    {
        private readonly ICommandRepository _commandRepository;
        private readonly IQueryRepository _queryRepository;
        private readonly ILogger<NotificationActivityService> _logger;

        public NotificationActivityService(
            ICommandRepository commandRepository,
            IQueryRepository queryRepository,
            ILogger<NotificationActivityService> logger)
        {
            _commandRepository = commandRepository;
            _queryRepository = queryRepository;
            _logger = logger;
        }

        public async Task LogAsync(NotificationActivityLog log)
        {
            if (log is null || string.IsNullOrWhiteSpace(log.EventType))
                return;

            try
            {
                var entity = new NotificationActivity
                {
                    CreatedOnUtc = DateTime.UtcNow,
                    Audience = string.IsNullOrWhiteSpace(log.Audience)
                        ? NotificationActivityLog.AudienceCustomer
                        : log.Audience.Trim(),
                    EventType = log.EventType.Trim(),
                    Title = Truncate(log.Title ?? log.EventType, 256),
                    Message = Truncate(log.Message ?? string.Empty, 2000),
                    UserId = log.UserId,
                    ActorUserId = log.ActorUserId,
                    RelatedEntityType = string.IsNullOrWhiteSpace(log.RelatedEntityType)
                        ? null
                        : Truncate(log.RelatedEntityType, 64),
                    RelatedEntityId = log.RelatedEntityId,
                    EmailSent = log.EmailSent,
                    SmsSent = log.SmsSent,
                };

                await _commandRepository.InsertAsync(entity);
                await _commandRepository.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to log notification activity {EventType}", log.EventType);
            }
        }

        public Result<List<NotificationActivityModel>> GetMyActivities(int userId, int take = 20)
        {
            var result = new Result<List<NotificationActivityModel>>();
            take = NormalizeTake(take);

            var rows = (
                from a in _queryRepository.Table<NotificationActivity>()
                where a.Audience == NotificationActivityLog.AudienceCustomer && a.UserId == userId
                orderby a.CreatedOnUtc descending
                select a
            ).Take(take).ToList();

            result.Data = Map(rows);
            return result;
        }

        public Result<List<NotificationActivityModel>> GetAdminActivities(int take = 20)
        {
            var result = new Result<List<NotificationActivityModel>>();
            take = NormalizeTake(take);

            var rows = (
                from a in _queryRepository.Table<NotificationActivity>()
                where a.Audience == NotificationActivityLog.AudienceAdmin
                orderby a.CreatedOnUtc descending
                select a
            ).Take(take).ToList();

            result.Data = Map(rows);
            return result;
        }

        public Result<List<NotificationActivityModel>> GetRecentActivities(int take = 20)
        {
            var result = new Result<List<NotificationActivityModel>>();
            take = NormalizeTake(take);

            var rows = (
                from a in _queryRepository.Table<NotificationActivity>()
                orderby a.CreatedOnUtc descending
                select a
            ).Take(take).ToList();

            result.Data = Map(rows);
            return result;
        }

        public async Task<Result<PaginatedList<NotificationActivityModel>>> GetFilteredActivitiesAsync(
            GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<NotificationActivityModel>>();
            dataGrid ??= new GridDataBound { PageIndex = 0, PageSize = 20 };
            if (dataGrid.PageSize <= 0) dataGrid.PageSize = 20;
            if (dataGrid.PageSize > 100) dataGrid.PageSize = 100;

            var list = await (
                from a in _queryRepository.Table<NotificationActivity>().AsNoTracking()
                join u in _queryRepository.Table<User>().AsNoTracking() on a.UserId equals u.Id into uj
                from u in uj.DefaultIfEmpty()
                orderby a.CreatedOnUtc descending
                select new NotificationActivityModel
                {
                    Id = a.Id,
                    CreatedOnUtc = a.CreatedOnUtc,
                    Audience = a.Audience,
                    EventType = a.EventType,
                    Title = a.Title,
                    Message = a.Message,
                    UserId = a.UserId,
                    UserName = u != null ? (u.Name ?? u.UserName ?? u.Email) : null,
                    ActorUserId = a.ActorUserId,
                    RelatedEntityType = a.RelatedEntityType,
                    RelatedEntityId = a.RelatedEntityId,
                    EmailSent = a.EmailSent,
                    SmsSent = a.SmsSent,
                }).ToPaginatedListAsync(
                    dataGrid,
                    ["Title", "Message", "EventType", "Audience", "UserName", "RelatedEntityType"]);

            result.Data = list;
            return result;
        }

        private List<NotificationActivityModel> Map(List<NotificationActivity> rows)
        {
            if (rows.Count == 0)
                return [];

            var userIds = rows
                .Select(r => r.UserId)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToList();

            var names = userIds.Count == 0
                ? new Dictionary<int, string>()
                : _queryRepository.Table<User>()
                    .Where(u => userIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.Name, u.UserName, u.Email })
                    .AsEnumerable()
                    .ToDictionary(
                        u => u.Id,
                        u => !string.IsNullOrWhiteSpace(u.Name)
                            ? u.Name!
                            : (!string.IsNullOrWhiteSpace(u.UserName) ? u.UserName! : (u.Email ?? $"#{u.Id}")));

            return rows.Select(a => new NotificationActivityModel
            {
                Id = a.Id,
                CreatedOnUtc = a.CreatedOnUtc,
                Audience = a.Audience,
                EventType = a.EventType,
                Title = a.Title,
                Message = a.Message,
                UserId = a.UserId,
                UserName = a.UserId.HasValue && names.TryGetValue(a.UserId.Value, out var n) ? n : null,
                ActorUserId = a.ActorUserId,
                RelatedEntityType = a.RelatedEntityType,
                RelatedEntityId = a.RelatedEntityId,
                EmailSent = a.EmailSent,
                SmsSent = a.SmsSent,
            }).ToList();
        }

        private static int NormalizeTake(int take)
            => take <= 0 ? 20 : Math.Min(take, 100);

        private static string Truncate(string value, int max)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Length <= max ? value : value[..max];
        }
    }
}
