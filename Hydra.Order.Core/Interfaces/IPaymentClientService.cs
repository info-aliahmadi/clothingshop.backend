using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Models;

namespace Hydra.Order.Core.Interfaces
{
    public interface IPaymentClientService
    {
        Task<Result<List<PaymentModel>>> CreateOrder(int userId);
        Task<Result<PaymentViewModel>> GetMyPaymentById(int userId, int paymentId);
        Task<Result<VerifyPaymentResultModel>> VerifyPayment(ConfirmOrderRequest confirmOrderRequest);

    }
}
