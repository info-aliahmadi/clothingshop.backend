using Hydra.Infrastructure.Notification.Models;

namespace Hydra.Infrastructure.Notification.Interface
{
    public interface IAdminNotificationService
    {
        /// <summary>
        /// Sends email and/or SMS for an admin event based on channel toggles and recipients,
        /// and always logs an activity row.
        /// </summary>
        Task NotifyAsync(
            AdminNotificationEvent eventType,
            string subject,
            IEnumerable<(string Label, string Value)> rows,
            int? actorUserId = null,
            int? relatedUserId = null,
            string? relatedEntityType = null,
            int? relatedEntityId = null);
    }
}
