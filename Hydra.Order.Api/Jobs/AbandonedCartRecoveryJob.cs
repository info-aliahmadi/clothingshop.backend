using Hydra.Order.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Hydra.Order.Api.Jobs
{
    /// <summary>
    /// Hangfire job: email/SMS logged-in users whose shopping cart has been idle.
    /// </summary>
    public class AbandonedCartRecoveryJob
    {
        private readonly IAbandonedCartRecoveryService _recoveryService;
        private readonly ILogger<AbandonedCartRecoveryJob> _logger;

        public AbandonedCartRecoveryJob(
            IAbandonedCartRecoveryService recoveryService,
            ILogger<AbandonedCartRecoveryJob> logger)
        {
            _recoveryService = recoveryService;
            _logger = logger;
        }

        public async Task ProcessAsync()
        {
            var notified = await _recoveryService.ProcessAbandonedCartsAsync();
            if (notified > 0)
            {
                _logger.LogInformation("Sent abandoned-cart reminders to {Count} user(s).", notified);
            }
        }
    }
}
