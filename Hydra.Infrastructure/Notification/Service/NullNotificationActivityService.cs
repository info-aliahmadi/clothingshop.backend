using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Infrastructure.Notification.Service
{
    /// <summary>
    /// Default no-op until Crm module registers the real <see cref="INotificationActivityService"/>.
    /// </summary>
    public class NullNotificationActivityService : INotificationActivityService
    {
        public Task LogAsync(NotificationActivityLog log) => Task.CompletedTask;

        public Result<List<NotificationActivityModel>> GetMyActivities(int userId, int take = 20)
            => new() { Data = [] };

        public Result<List<NotificationActivityModel>> GetAdminActivities(int take = 20)
            => new() { Data = [] };

        public Result<List<NotificationActivityModel>> GetRecentActivities(int take = 20)
            => new() { Data = [] };

        public Task<Result<PaginatedList<NotificationActivityModel>>> GetFilteredActivitiesAsync(
            GridDataBound dataGrid)
            => Task.FromResult(new Result<PaginatedList<NotificationActivityModel>>
            {
                Data = new PaginatedList<NotificationActivityModel>(
                    [],
                    0,
                    dataGrid?.PageIndex ?? 0,
                    dataGrid?.PageSize > 0 ? dataGrid.PageSize : 20)
            });
    }
}
