using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Models.GiftCard;

namespace Hydra.Order.Core.Interfaces
{
    public interface IGiftCardService
    {
        Task<Result<PrepareGiftCardPaymentModel>> PurchaseAsync(int userId, PurchaseGiftCardRequest request);

        Task<Result<VerifyGiftCardPurchaseModel>> ConfirmPurchaseAsync(int userId, ConfirmGiftCardPurchaseRequest request);

        Task<Result<GiftCardModel>> GetMyPurchasedByIdAsync(int userId, int giftCardId);

        Task<Result<List<GiftCardModel>>> GetMyListAsync(int userId, int take = 50);

        Task<Result<PaginatedList<GiftCardPurchaseModel>>> GetMyPurchasesAsync(int userId, int pageIndex = 1, int pageSize = 10);

        Task<Result<GiftCardPurchaseModel>> GetMyPurchaseByIdAsync(int userId, int purchaseId);

        Task<Result<int>> GetMyActiveCountAsync(int userId);

        /// <summary>Admin paged list (codes masked).</summary>
        Task<Result<PaginatedList<AdminGiftCardModel>>> GetAdminListAsync(GridDataBound dataGrid);

        /// <summary>Admin detail with full code.</summary>
        Task<Result<AdminGiftCardModel>> GetAdminByIdAsync(int giftCardId);

        /// <summary>Disable an active gift card (support action).</summary>
        Task<Result> DisableByAdminAsync(int giftCardId);

        /// <summary>Re-enable a disabled gift card (support action).</summary>
        Task<Result> EnableByAdminAsync(int giftCardId);
    }
}
