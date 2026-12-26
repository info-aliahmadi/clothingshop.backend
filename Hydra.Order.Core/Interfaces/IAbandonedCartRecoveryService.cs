namespace Hydra.Order.Core.Interfaces
{
    /// <summary>
    /// Finds logged-in users with idle shopping carts and sends recovery notifications.
    /// </summary>
    public interface IAbandonedCartRecoveryService
    {
        /// <summary>
        /// Processes abandoned carts and sends email/SMS reminders.
        /// Returns the number of users notified.
        /// </summary>
        Task<int> ProcessAbandonedCartsAsync();
    }
}
