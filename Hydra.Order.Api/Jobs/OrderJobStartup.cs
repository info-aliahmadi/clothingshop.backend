using Hangfire;
using Microsoft.AspNetCore.Builder;

namespace Hydra.Order.Api.Jobs
{
    public static class OrderJobStartup
    {
        public const string ExpireUnpaidOrdersJobId = "expire-unpaid-orders";
        public const string AbandonedCartRecoveryJobId = "abandoned-cart-recovery";

        /// <summary>
        /// Registers order-related Hangfire recurring jobs. Call after Hangfire server is configured.
        /// </summary>
        public static void UseOrderJobs(this WebApplication app)
        {
            // Every 5 minutes — cancels unpaid Pending orders older than UNPAID_ORDER_EXPIRY_MINUTES.
            RecurringJob.AddOrUpdate<UnpaidOrderExpiryJob>(
                ExpireUnpaidOrdersJobId,
                job => job.ExpireAsync(),
                "*/5 * * * *");

            // Hourly — remind logged-in users with idle shopping carts (ABANDONED_CART_* settings).
            RecurringJob.AddOrUpdate<AbandonedCartRecoveryJob>(
                AbandonedCartRecoveryJobId,
                job => job.ProcessAsync(),
                "0 * * * *");
        }
    }
}
