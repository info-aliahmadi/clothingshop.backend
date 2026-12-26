using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Models.Credit;

namespace Hydra.Order.Core.Interfaces
{
    public interface ICreditService
    {
        Task<Result<StoreCreditAccountModel>> GetBalanceAsync(int userId);

        Task<Result<PaginatedList<StoreCreditTransactionModel>>> GetTransactionsAsync(int userId, int pageIndex = 1, int pageSize = 10);

        Task<Result<List<CreditTopUpModel>>> GetTopUpsAsync(int userId, int take = 50);

        Task<Result<CreditTopUpModel>> GetTopUpByIdAsync(int userId, int topUpId);

        Task<Result<PrepareCreditTopUpModel>> CreateTopUpAsync(int userId, CreateCreditTopUpRequest request);

        Task<Result<VerifyCreditTopUpModel>> ConfirmTopUpAsync(int userId, ConfirmCreditTopUpRequest request);

        Task<Result<StoreCreditAccountModel>> RedeemGiftCardAsync(int userId, RedeemGiftCardToCreditRequest request);

        /// <summary>Credits wallet from a gift-card redeem. Idempotent per giftCardId.</summary>
        Task<Result> CreditFromGiftCardAsync(int userId, int giftCardId, decimal amount, string? reference = null);

        /// <summary>Credits wallet from a paid top-up. Idempotent per topUpId.</summary>
        Task<Result> CreditFromTopUpAsync(int userId, int topUpId, decimal amount, string? reference = null);

        /// <summary>Hold credit for an unpaid order. Idempotent per orderId.</summary>
        Task<Result> ReserveForOrderAsync(int userId, int orderId, decimal amount);

        /// <summary>Finalize reserved credit after order is paid. Idempotent per orderId.</summary>
        Task<Result> CaptureForOrderAsync(int userId, int orderId);

        /// <summary>Return reserved credit when order is cancelled/expired. Idempotent per orderId.</summary>
        Task<Result> ReleaseForOrderAsync(int userId, int orderId);

        /// <summary>Credit wallet from an approved order return. Idempotent per returnId.</summary>
        Task<Result> CreditFromOrderReturnAsync(int userId, int orderId, int returnId, decimal amount, string? reference = null);

        /// <summary>Hold credit for a pending cash withdrawal. Idempotent per withdrawalId.</summary>
        Task<Result> ReserveForWithdrawalAsync(int userId, int withdrawalId, decimal amount);

        /// <summary>Finalize withdrawal after admin paid out. Idempotent per withdrawalId.</summary>
        Task<Result> CaptureForWithdrawalAsync(int userId, int withdrawalId);

        /// <summary>Release withdrawal hold when rejected. Idempotent per withdrawalId.</summary>
        Task<Result> ReleaseForWithdrawalAsync(int userId, int withdrawalId);

        Task<Result<CreditWithdrawalRequestModel>> CreateWithdrawalAsync(int userId, CreateCreditWithdrawalRequest request);

        Task<Result<List<CreditWithdrawalRequestModel>>> GetMyWithdrawalsAsync(int userId, int take = 50);

        Task<Result<CreditWithdrawalRequestModel>> GetMyWithdrawalByIdAsync(int userId, int withdrawalId);

        Task<Result<PaginatedList<CreditWithdrawalRequestModel>>> GetAdminWithdrawalListAsync(GridDataBound dataGrid);

        Task<Result<CreditWithdrawalRequestModel>> GetAdminWithdrawalByIdAsync(int withdrawalId);

        /// <summary>Paid order card PANs + prior withdrawal IBANs/cards for admin verification.</summary>
        Task<Result<AdminUserPaymentAccountsModel>> GetAdminUserPaymentAccountsAsync(int userId, int take = 50);

        Task<Result<CreditWithdrawalRequestModel>> RejectWithdrawalAsync(int adminUserId, RejectCreditWithdrawalRequest request);

        Task<Result<CreditWithdrawalRequestModel>> MarkWithdrawalPaidAsync(int adminUserId, MarkCreditWithdrawalPaidRequest request);

        /// <summary>Admin paged store-credit accounts (one per user).</summary>
        Task<Result<PaginatedList<AdminStoreCreditAccountListModel>>> GetAdminAccountListAsync(GridDataBound dataGrid);

        /// <summary>Admin paged top-up list.</summary>
        Task<Result<PaginatedList<AdminCreditTopUpModel>>> GetAdminTopUpListAsync(GridDataBound dataGrid);

        /// <summary>Admin top-up detail.</summary>
        Task<Result<AdminCreditTopUpModel>> GetAdminTopUpByIdAsync(int topUpId);

        /// <summary>Admin wallet: balance, ledger, and top-ups for a user (does not create account).</summary>
        Task<Result<AdminStoreCreditAccountModel>> GetAdminAccountByUserIdAsync(int userId, int take = 50);
    }
}
