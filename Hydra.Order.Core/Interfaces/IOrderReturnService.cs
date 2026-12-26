using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Models.Return;

namespace Hydra.Order.Core.Interfaces
{
    public interface IOrderReturnService
    {
        Task<Result<OrderReturnRequestModel>> CreateAsync(int userId, CreateOrderReturnRequest request);

        Task<Result<List<OrderReturnRequestModel>>> GetMyListAsync(int userId, int take = 50);

        Task<Result<OrderReturnRequestModel>> GetMyByIdAsync(int userId, int returnId);

        Task<Result<PaginatedList<OrderReturnRequestModel>>> GetAdminListAsync(GridDataBound dataGrid);

        Task<Result<OrderReturnRequestModel>> GetAdminByIdAsync(int returnId);

        Task<Result<OrderReturnRequestModel>> ApproveAsync(int adminUserId, ApproveOrderReturnRequest request);

        Task<Result<OrderReturnRequestModel>> RejectAsync(int adminUserId, RejectOrderReturnRequest request);
    }
}
