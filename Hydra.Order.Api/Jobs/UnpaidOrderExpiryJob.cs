using Hydra.Order.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Hydra.Order.Api.Jobs
{
    /// <summary>
    /// Hangfire job: cancel unpaid Pending orders past the expiry window,
    /// release reserved stock, and Release any store-credit hold (via CancelPendingOrderInternalAsync).
    /// </summary>
    public class UnpaidOrderExpiryJob
    {
        private readonly IOrderService _orderService;
        private readonly ILogger<UnpaidOrderExpiryJob> _logger;

        public UnpaidOrderExpiryJob(IOrderService orderService, ILogger<UnpaidOrderExpiryJob> logger)
        {
            _orderService = orderService;
            _logger = logger;
        }

        public async Task ExpireAsync()
        {
            var expiredCount = await _orderService.ExpireUnpaidPendingOrdersAsync();
            if (expiredCount > 0)
            {
                _logger.LogInformation("Expired {Count} unpaid pending order(s).", expiredCount);
            }
        }
    }
}
