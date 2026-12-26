using Hydra.Crm.Core.Models.Message;

namespace Hydra.Crm.Core.Interfaces
{
    public interface IMessageNotificationService
    {
        /// <summary>
        /// Sends email + push notifications for a newly sent (non-draft) message.
        /// Failures are logged and must not break message delivery.
        /// </summary>
        Task NotifyMessageSentAsync(MessageModel message);
    }
}
