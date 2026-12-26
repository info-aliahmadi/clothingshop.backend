using Hydra.Infrastructure.Notification.Models;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Infrastructure.Notification.Interface
{
    public interface INotificationActivityService
    {
        Task LogAsync(NotificationActivityLog log);

        Result<List<NotificationActivityModel>> GetMyActivities(int userId, int take = 20);

        Result<List<NotificationActivityModel>> GetAdminActivities(int take = 20);

        Result<List<NotificationActivityModel>> GetRecentActivities(int take = 20);

        Task<Result<PaginatedList<NotificationActivityModel>>> GetFilteredActivitiesAsync(
            GridDataBound dataGrid);
    }
}
