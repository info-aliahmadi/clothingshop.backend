using Hydra.Infrastructure.Notification.Email.Models;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Infrastructure.Notification.Email.Interface
{
    public interface IEmailService
    {
        bool IsEnabled();
        Result<bool> Send(EmailMessage emailMessage);
        List<EmailMessage> ReceiveEmail();
    }
}
