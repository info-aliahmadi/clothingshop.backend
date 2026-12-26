using Hydra.Infrastructure.Notification.Models;

namespace Hydra.Infrastructure.Notification.Interface
{
    public interface ICustomerNotificationService
    {
        /// <summary>
        /// Sends email and/or SMS for a customer event based on channel enablement and available contacts.
        /// </summary>
        Task NotifyAsync(CustomerNotificationEvent eventType, CustomerNotificationPayload payload);
    }
}
