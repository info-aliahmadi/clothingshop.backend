using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Models;

namespace Hydra.Order.Core.Interfaces
{
    public interface IPaymentService
    {

        // User-facing methods

        /// <summary>
        /// Creates a ZarinPal authority and a <c>Sale.Payment</c> row for the given purpose.
        /// Domain services (Order / Credit / Gift) call this — they never talk to ZarinPal directly.
        /// </summary>
        Task<Result<PreparePaymentModel>> PreparePaymentAsync(
            int userId,
            decimal amount,
            string? userMobile,
            string? userEmail,
            PaymentMethod paymentMethod,
            PaymentPurpose purpose,
            int? orderId = null,
            int? creditTopUpId = null,
            int? giftCardPurchaseId = null);

        /// <summary>
        /// Verifies a gateway Payment by authority. <paramref name="expectedPurpose"/> must match the row.
        /// </summary>
        Task<Result<VerifyPaymentResultModel>> VerifyPayment(
            ConfirmOrderRequest confirmOrderRequest,
            PaymentPurpose expectedPurpose = PaymentPurpose.Order);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        Task<Result<List<PaymentModel>>> GetMyPayments(int userId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="paymentId"></param>
        /// <returns></returns>
        Task<Result<PaymentViewModel>> GetMyPaymentById(int userId, int paymentId);



        // dashboard
        Task<Result<PaymentViewModel>> GetOrderPaymentById(int id);
        Task<Result<PaginatedList<PaymentModel>>> GetList(GridDataBound dataGrid);
        Task<Result<PaymentModel>> GetById(int id);
        Task<Result<PaymentModel>> Add(PaymentModel paymentModel);
        Task<Result<PaymentModel>> Update(PaymentModel paymentModel);
        Task<Result> Delete(int id);
    }
}
