using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Models.Zarinpal;

namespace Hydra.Order.Core.Interfaces.Zarinpal
{
    public interface IZarinpalClientService
    {
        /// <summary>
        /// Creates a new Zarinpal payment request.
        /// </summary>
        /// <param name="amount">Payment amount.</param>
        /// <param name="mobile">Customer mobile number.</param>
        /// <param name="email">Customer email address.</param>
        /// <param name="orderId">Your internal order identifier.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<Result<ZarinpalCreatePaymentResponse>> CreatePaymentAsync(
            string orderId,
            int amount,
            string? mobile,
            string? email,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Verifies a Zarinpal payment.
        /// </summary>
        /// <param name="amount">Payment amount.</param>
        /// <param name="authority">Zarinpal payment authority.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task<Result<ZarinpalVerifyPaymentResponse>> VerifyPaymentAsync(
            int amount,
            string authority,
            CancellationToken cancellationToken = default);
    }
}
