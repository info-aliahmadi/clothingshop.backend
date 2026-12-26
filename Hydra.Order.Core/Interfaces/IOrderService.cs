using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Models;

namespace Hydra.Order.Core.Interfaces
{
    public interface IOrderService
    {

        // User-facing methods
        Task<Result<PaginatedList<OrderModel>>> GetMyOrders(int userId, int pageIndex = 1, int pageSize = 10);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="orderId"></param>
        /// <returns></returns>
        Task<Result<OrderModel>> GetMyOrderById(int userId, int orderId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="orderId"></param>
        /// <returns></returns>
        Task<Result<List<OrderItemModel>>> GetMyOrderItems(int userId, int orderId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        Task<Result<UserOrderStatisticsModel>> GetMyStatistics(int userId);

        /// <summary>
        /// Admin dashboard home overview (KPIs, series, recent orders/payments).
        /// </summary>
        Task<Result<AdminDashboardOverviewModel>> GetAdminDashboardOverview();

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<Result<PreparePaymentModel>> CreateOrder(int userId, CreateOrderRequest request);
        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="transactionTrackingCode">AuthorityId</param>
        /// <param name="status"></param>
        /// <returns></returns>
        Task<Result<VerifyPaymentResultModel>> ConfirmOrder(int userId, ConfirmOrderRequest confirmOrderRequest);
        /// <summary>
        /// Creates a new ZarinPal payment for an existing unpaid order (no new order).
        /// </summary>
        Task<Result<PreparePaymentModel>> RetryPayment(int userId, int orderId);
        Task<Result> CancelOrder(int userId, int orderId);

        /// <summary>
        /// Cancels unpaid Pending orders older than <see cref="Hydra.Kernel.DefaultSetting.UNPAID_ORDER_EXPIRY_MINUTES"/>.
        /// Releases reserved stock, voids pending payments, and removes OrderDiscount rows.
        /// </summary>
        /// <returns>Number of orders expired.</returns>
        Task<int> ExpireUnpaidPendingOrdersAsync();

        /// <summary>
        /// Generates a PDF invoice for an order owned by the user (paid / authorized orders only).
        /// </summary>
        Task<Result<byte[]>> DownloadInvoice(int userId, int orderId);

        /// <summary>
        /// Generates a PDF invoice for admin (paid / authorized orders only, any user).
        /// </summary>
        Task<Result<byte[]>> DownloadAdminInvoice(int orderId);

        Task<Result<PaginatedList<OrderModel>>> GetList(GridDataBound dataGrid);
        Task<Result<PaginatedList<OrderModel>>> GetTrashList(GridDataBound dataGrid);
        Task<Result<OrderModel>> GetById(int id);
        Task<Result<OrderModel>> Update(OrderModel orderModel);
        Task<Result<OrderChangeStatusModel>> UpdateState(OrderChangeStatusModel orderModel);

        /// <summary>Soft-deletes an order (sets Deleted = true).</summary>
        Task<Result> Delete(int id);

        /// <summary>Restores a soft-deleted order.</summary>
        Task<Result> Restore(int id);

        /// <summary>Permanently removes an order from the data store.</summary>
        Task<Result> Remove(int id);

        /// <summary>Admin cancel for pending unpaid orders (releases stock, voids payments).</summary>
        Task<Result> CancelOrderByAdmin(int orderId);

        Task<Result<List<OrderNoteModel>>> GetOrderNotes(int orderId);
        Task<Result<OrderNoteModel>> AddOrderNote(int userId, OrderNoteModel noteModel);
    }
}
