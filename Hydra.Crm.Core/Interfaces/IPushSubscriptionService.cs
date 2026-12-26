using Hydra.Crm.Core.Models.Push;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Crm.Core.Interfaces
{
    public interface IPushSubscriptionService
    {
        Task<Result<bool>> SubscribeAsync(int userId, PushSubscriptionModel model);
        Task<Result<bool>> UnsubscribeAsync(int userId, string endpoint);
        Task NotifyUsersAsync(IEnumerable<int> userIds, string title, string body, string? url = null);
        string? GetPublicVapidKey();
    }
}