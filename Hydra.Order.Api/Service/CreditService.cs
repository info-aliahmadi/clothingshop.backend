using Hydra.Kernel.Enums;
using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Kernel;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Resources;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Models;
using Hydra.Order.Core.Models.Credit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Hydra.Order.Api.Services
{
    /// <summary>
    /// Store-credit wallet: fund via top-up / gift redeem; spend on orders via Reserve → Capture / Release.
    /// </summary>
    public class CreditService : ICreditService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly CheckoutGateway _gateway;
        private readonly IPaymentService _paymentService;
        private readonly IAdminNotificationService _adminNotificationService;
        private readonly ICustomerNotificationService _customerNotificationService;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public CreditService(
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            CheckoutGateway gateway,
            IPaymentService paymentService,
            IAdminNotificationService adminNotificationService,
            ICustomerNotificationService customerNotificationService,
            IStringLocalizer<SharedResource> localizer)
        {
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _gateway = gateway;
            _paymentService = paymentService;
            _adminNotificationService = adminNotificationService;
            _customerNotificationService = customerNotificationService;
            _localizer = localizer;
        }

        public Task<Result<StoreCreditAccountModel>> GetBalanceAsync(int userId) =>
            GetBalanceAsync(userId, _gateway.Settings.Unit);

        private async Task<Result<StoreCreditAccountModel>> GetBalanceAsync(int userId, CurrencyType currency)
        {
            var result = new Result<StoreCreditAccountModel>();
            var account = await GetOrCreateAccountEntityAsync(userId, currency);
            result.Data = Map(account);
            return result;
        }

        public async Task<Result<PaginatedList<StoreCreditTransactionModel>>> GetTransactionsAsync(
            int userId,
            int pageIndex = 1,
            int pageSize = 10)
        {
            var result = new Result<PaginatedList<StoreCreditTransactionModel>>();
            pageIndex = Math.Max(1, pageIndex);
            pageSize = Math.Clamp(pageSize, 1, 50);

            var accountId = await _queryRepository.Table<StoreCreditAccount>()
                .Where(x => x.UserId == userId && x.CurrencyType == _gateway.Settings.Unit)
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync();

            if (accountId is null)
            {
                result.Data = new PaginatedList<StoreCreditTransactionModel>(
                    new List<StoreCreditTransactionModel>(),
                    0,
                    pageIndex,
                    pageSize);
                return result;
            }

            var query = _queryRepository.Table<StoreCreditTransaction>()
                .Where(x => x.StoreCreditAccountId == accountId.Value);

            var totalItems = await query.LongCountAsync();

            var items = await query
                .OrderByDescending(x => x.CreatedOnUtc)
                .ThenByDescending(x => x.Id)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new StoreCreditTransactionModel
                {
                    Id = x.Id,
                    TransactionType = x.TransactionType,
                    Amount = x.Amount,
                    AvailableBalanceAfter = x.AvailableBalanceAfter,
                    ReservedBalanceAfter = x.ReservedBalanceAfter,
                    GiftCardId = x.GiftCardId,
                    CreditTopUpId = x.CreditTopUpId,
                    OrderId = x.OrderId,
                    OrderReturnRequestId = x.OrderReturnRequestId,
                    CreditWithdrawalRequestId = x.CreditWithdrawalRequestId,
                    Reference = x.Reference,
                    CreatedOnUtc = x.CreatedOnUtc,
                })
                .ToListAsync();

            await EnrichTransactionDetailsAsync(items);

            result.Data = new PaginatedList<StoreCreditTransactionModel>(items, totalItems, pageIndex, pageSize);
            return result;
        }

        public async Task<Result<List<CreditTopUpModel>>> GetTopUpsAsync(int userId, int take = 50)
        {
            var result = new Result<List<CreditTopUpModel>>();
            take = Math.Clamp(take, 1, 100);

            var rows = await (
                from t in _queryRepository.Table<CreditTopUp>()
                where t.UserId == userId
                join p in _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    on t.PaymentId equals p.Id into pj
                from p in pj.DefaultIfEmpty()
                orderby t.CreatedOnUtc descending
                select new CreditTopUpModel
                {
                    Id = t.Id,
                    Amount = t.Amount,
                    CurrencyType = t.CurrencyType,
                    PaymentMethodId = p != null ? p.PaymentMethodId : null,
                    PaymentProviderId = p != null ? p.PaymentProviderId : null,
                    PaymentStatusId = t.PaymentStatusId,
                    TransactionTrackingCode = p != null ? p.TransactionTrackingCode : null,
                    PaymentTrackingCode = p != null ? p.PaymentTrackingCode : null,
                    PaymentDateUtc = t.PaymentDateUtc ?? (p != null ? p.PaymentDateUtc : null),
                    CreatedOnUtc = t.CreatedOnUtc,
                })
                .Take(take)
                .ToListAsync();

            result.Data = rows;
            return result;
        }

        public async Task<Result<CreditTopUpModel>> GetTopUpByIdAsync(int userId, int topUpId)
        {
            var result = new Result<CreditTopUpModel>();
            var row = await (
                from t in _queryRepository.Table<CreditTopUp>()
                where t.Id == topUpId && t.UserId == userId
                join p in _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    on t.PaymentId equals p.Id into pj
                from p in pj.DefaultIfEmpty()
                select new CreditTopUpModel
                {
                    Id = t.Id,
                    Amount = t.Amount,
                    CurrencyType = t.CurrencyType,
                    PaymentMethodId = p != null ? p.PaymentMethodId : null,
                    PaymentProviderId = p != null ? p.PaymentProviderId : null,
                    PaymentStatusId = t.PaymentStatusId,
                    TransactionTrackingCode = p != null ? p.TransactionTrackingCode : null,
                    PaymentTrackingCode = p != null ? p.PaymentTrackingCode : null,
                    PaymentDateUtc = t.PaymentDateUtc ?? (p != null ? p.PaymentDateUtc : null),
                    CreatedOnUtc = t.CreatedOnUtc,
                })
                .FirstOrDefaultAsync();

            if (row is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["CreditTopUpNotFound"];
                return result;
            }

            result.Data = row;
            return result;
        }

        public async Task<Result<PrepareCreditTopUpModel>> CreateTopUpAsync(int userId, CreateCreditTopUpRequest request)
        {
            var result = new Result<PrepareCreditTopUpModel>();
            // Validate the active route before creating a pending purchase.
            if (_gateway.Provider is not { } provider || request.CurrencyType != _gateway.Settings.Unit ||
                (request.PaymentProviderId.HasValue && request.PaymentProviderId != provider))
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _localizer["OnlinePaymentsUnavailable"] };

            var amount = request.Amount;
            if (!_gateway.Wallet.TopUp.Enabled)
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _localizer["WalletActionUnavailable"] };
            if (!_gateway.Wallet.TopUp.Accepts(amount))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["CreditTopUpAmountOutOfRange"];
                return result;
            }

            var topUp = new CreditTopUp
            {
                UserId = userId,
                Amount = amount,
                CurrencyType = _gateway.Settings.Unit,
                PaymentStatusId = PaymentStatus.Pending,
                CustomerIp = request.CustomerIp ?? string.Empty,
                CreatedOnUtc = DateTime.UtcNow,
            };

            await _commandRepository.InsertAsync(topUp);
            await _commandRepository.SaveChangesAsync();

            var user = await _queryRepository.Table<User>().FirstOrDefaultAsync(u => u.Id == userId);
            var paymentResult = await _paymentService.PreparePaymentAsync(
                userId,
                amount,
                user?.PhoneNumber,
                user?.Email,
                provider,
                PaymentPurpose.CreditTopUp,
                creditTopUpId: topUp.Id);

            if (!paymentResult.Succeeded)
            {
                topUp.PaymentStatusId = PaymentStatus.Failed;
                _commandRepository.Update(topUp);
                await _commandRepository.SaveChangesAsync();
                result.Status = paymentResult.Status;
                result.Message = paymentResult.Message;
                result.Errors = paymentResult.Errors;
                result.Data = new PrepareCreditTopUpModel { TopUpId = topUp.Id, Amount = amount };
                return result;
            }

            topUp.PaymentId = paymentResult.Data!.PaymentId;
            topUp.PaymentStatusId = PaymentStatus.Pending;
            _commandRepository.Update(topUp);
            await _commandRepository.SaveChangesAsync();

            result.Data = new PrepareCreditTopUpModel
            {
                TopUpId = topUp.Id,
                Amount = amount,
                RedirectUrl = paymentResult.Data.RedirectUrl,
            };
            return result;
        }

        public async Task<Result<VerifyCreditTopUpModel>> ConfirmTopUpAsync(int userId, ConfirmCreditTopUpRequest request)
        {
            var result = new Result<VerifyCreditTopUpModel>();

            var verify = await _paymentService.VerifyPayment(
                new ConfirmOrderRequest { Authority = request.Authority },
                PaymentPurpose.CreditTopUp, userId);

            if (verify.Data is null || verify.Data.CreditTopUpId is not int topUpId)
            {
                result.Status = verify.Status == ResultStatusEnum.Succeeded
                    ? ResultStatusEnum.NotFound
                    : verify.Status;
                result.Message = verify.Message ?? _localizer["CreditTopUpNotFound"];
                result.Errors = verify.Errors;
                return result;
            }

            var topUp = await _queryRepository.Table<CreditTopUp>()
                .FirstOrDefaultAsync(x => x.Id == topUpId && x.UserId == userId && x.PaymentId == verify.Data.PaymentId);

            if (topUp is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["CreditTopUpNotFound"];
                return result;
            }

            if (topUp.PaymentStatusId == PaymentStatus.Paid)
            {
                var balance = await GetBalanceAsync(userId, topUp.CurrencyType);
                result.Data = new VerifyCreditTopUpModel
                {
                    TopUpId = topUp.Id,
                    Succeeded = true,
                    CurrencyType = topUp.CurrencyType,
                    Amount = topUp.Amount,
                    AvailableBalance = balance.Data?.AvailableBalance ?? 0,
                    PaymentTrackingCode = verify.Data.PaymentTrackingCode,
                };
                return result;
            }

            if (!verify.Succeeded)
            {
                topUp.PaymentStatusId = PaymentStatus.Failed;
                topUp.PaymentId = verify.Data.PaymentId;
                _commandRepository.Update(topUp);
                await _commandRepository.SaveChangesAsync();
                result.Status = verify.Status;
                result.Message = verify.Message;
                result.Errors = verify.Errors;
                result.Data = new VerifyCreditTopUpModel { TopUpId = topUp.Id, Succeeded = false };
                return result;
            }

            // A repeated callback cannot issue a second card or credit the same purchase twice.
            using var settlement = await _commandRepository.BeginTransactionAsync();
            var claimed = await _queryRepository.Table<CreditTopUp>()
                .Where(x => x.Id == topUp.Id && x.PaymentId == verify.Data.PaymentId && x.PaymentStatusId == PaymentStatus.Pending)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.PaymentStatusId, PaymentStatus.Paid));
            if (claimed != 1)
                return new() { Status = ResultStatusEnum.Failed, Message = _localizer["PaymentAlreadyProcessed"] };

            var refId = verify.Data.PaymentTrackingCode;
            topUp.PaymentStatusId = PaymentStatus.Paid;
            topUp.PaymentDateUtc = DateTime.UtcNow;
            topUp.PaymentId = verify.Data.PaymentId;
            _commandRepository.Update(topUp);
            await _commandRepository.SaveChangesAsync();

            var creditResult = await CreditFromTopUpAsync(userId, topUp.Id, topUp.Amount, $"topup:{topUp.Id}");
            if (!creditResult.Succeeded)
            {
                result.Status = creditResult.Status;
                result.Message = creditResult.Message;
                result.Errors = creditResult.Errors;
                return result;
            }

            settlement.Commit();
            var after = await GetBalanceAsync(userId, topUp.CurrencyType);
            result.Data = new VerifyCreditTopUpModel
            {
                TopUpId = topUp.Id,
                Succeeded = true,
                CurrencyType = topUp.CurrencyType,
                Amount = topUp.Amount,
                AvailableBalance = after.Data?.AvailableBalance ?? 0,
                PaymentTrackingCode = refId,
            };

            await NotifyCreditTopUpPaidAsync(userId, topUp, after.Data?.AvailableBalance ?? 0, refId);
            return result;
        }

        private async Task NotifyCreditTopUpPaidAsync(
            int userId,
            CreditTopUp topUp,
            decimal availableBalance,
            string? paymentTrackingCode)
        {
            var user = await _queryRepository.Table<User>()
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);
            var display = FormatUserDisplay(user, userId);

            await _adminNotificationService.NotifyAsync(
                AdminNotificationEvent.CreditTopUpPaid,
                _localizer["AdminEmailCreditTopUpSubject", topUp.Id].Value,
                [
                    (_localizer["AdminLabelTopUpId"].Value, topUp.Id.ToString()),
                    (_localizer["AdminLabelCustomer"].Value, display),
                    (_localizer["AdminLabelEmail"].Value, user?.Email ?? "-"),
                    (_localizer["AdminLabelAmount"].Value, topUp.Amount.ToString(topUp.CurrencyType == CurrencyType.Toman ? "N0" : "N2")),
                    (_localizer["AdminLabelAvailableBalance"].Value, availableBalance.ToString(topUp.CurrencyType == CurrencyType.Toman ? "N0" : "N2")),
                    (_localizer["AdminLabelPaymentRef"].Value, paymentTrackingCode ?? "-"),
                ],
                actorUserId: userId,
                relatedUserId: userId,
                relatedEntityType: "CreditTopUp",
                relatedEntityId: topUp.Id);

            await _customerNotificationService.NotifyAsync(
                CustomerNotificationEvent.CreditTopUpPaid,
                new CustomerNotificationPayload
                {
                    ToEmail = user?.Email,
                    ToPhone = user?.PhoneNumber,
                    CustomerName = user?.Name,
                    UserId = userId,
                    RelatedEntityType = "CreditTopUp",
                    RelatedEntityId = topUp.Id,
                    FinalPrice = topUp.Amount,
                });
        }

        private static string FormatUserDisplay(User? user, int userId)
        {
            if (user is null) return $"User #{userId}";
            if (!string.IsNullOrWhiteSpace(user.Name)) return user.Name.Trim();
            if (!string.IsNullOrWhiteSpace(user.Email)) return user.Email.Trim();
            return $"User #{userId}";
        }

        public async Task<Result<StoreCreditAccountModel>> RedeemGiftCardAsync(int userId, RedeemGiftCardToCreditRequest request)
        {
            var result = new Result<StoreCreditAccountModel>();
            if (!_gateway.Wallet.AllowRedemption)
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _localizer["WalletActionUnavailable"] };
            var code = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(code))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["GiftCardCodeInvalid"];
                return result;
            }

            var giftCard = await _queryRepository.Table<GiftCard>()
                .FirstOrDefaultAsync(g => g.Code == code);

            if (giftCard is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["GiftCardNotFound"];
                return result;
            }

            if (giftCard.Status == GiftCardStatus.Disabled)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["GiftCardDisabled"];
                return result;
            }

            if (giftCard.Status == GiftCardStatus.FullyRedeemed || giftCard.RemainingValue <= 0)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["GiftCardAlreadyRedeemed"];
                return result;
            }

            var now = DateTime.UtcNow;
            if (giftCard.ExpiresOnUtc.HasValue && giftCard.ExpiresOnUtc.Value < now)
            {
                giftCard.Status = GiftCardStatus.Expired;
                _commandRepository.Update(giftCard);
                await _commandRepository.SaveChangesAsync();
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["GiftCardExpired"];
                return result;
            }

            // Do not redeem a card into a wallet denominated in another currency.
            if (giftCard.CurrencyType != _gateway.Settings.Unit)
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _localizer["GiftCardCurrencyMismatch"] };
            var creditAmount = giftCard.RemainingValue;

            giftCard.RemainingValue = 0;
            giftCard.Status = GiftCardStatus.FullyRedeemed;
            giftCard.RedeemedByUserId = userId;
            giftCard.RedeemedOnUtc = now;
            _commandRepository.Update(giftCard);
            await _commandRepository.SaveChangesAsync();

            var creditResult = await CreditFromGiftCardAsync(userId, giftCard.Id, creditAmount, "redeem:" + giftCard.Id);
            if (!creditResult.Succeeded)
            {
                giftCard.RemainingValue = creditAmount;
                giftCard.Status = GiftCardStatus.Active;
                giftCard.RedeemedByUserId = null;
                giftCard.RedeemedOnUtc = null;
                _commandRepository.Update(giftCard);
                await _commandRepository.SaveChangesAsync();

                result.Status = creditResult.Status;
                result.Message = creditResult.Message;
                result.Errors = creditResult.Errors;
                return result;
            }

            var balance = await GetBalanceAsync(userId);
            result.Data = balance.Data;
            result.Message = _localizer["GiftCardRedeemed"];

            await NotifyGiftCardRedeemedAsync(userId, giftCard, creditAmount);
            return result;
        }

        /// <summary>
        /// Notifies the gift-card purchaser that their card was redeemed, including who redeemed it.
        /// </summary>
        private async Task NotifyGiftCardRedeemedAsync(int redeemerUserId, GiftCard giftCard, decimal amount)
        {
            var purchaserId = giftCard.PurchasedByUserId;
            var redeemer = await _queryRepository.Table<User>()
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == redeemerUserId);
            var redeemerName = FormatUserDisplay(redeemer, redeemerUserId);

            // Always notify the purchaser (even if they redeemed their own card).
            var purchaser = await _queryRepository.Table<User>()
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == purchaserId);

            await _customerNotificationService.NotifyAsync(
                CustomerNotificationEvent.GiftCardRedeemed,
                new CustomerNotificationPayload
                {
                    ToEmail = purchaser?.Email,
                    ToPhone = purchaser?.PhoneNumber,
                    CustomerName = purchaser?.Name,
                    UserId = purchaserId,
                    ActorUserId = redeemerUserId,
                    ActorDisplayName = redeemerName,
                    RelatedEntityType = "GiftCard",
                    RelatedEntityId = giftCard.Id,
                    FinalPrice = amount,
                    GiftCardCode = giftCard.Code,
                });
        }

        public async Task<Result> CreditFromGiftCardAsync(int userId, int giftCardId, decimal amount, string? reference = null)
        {
            var result = new Result();
            amount = RoundMoney(amount);
            if (amount <= 0)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["StoreCreditAmountInvalid"];
                return result;
            }

            var already = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.GiftCardId == giftCardId &&
                    x.TransactionType == StoreCreditTransactionType.GiftCardRedeem);
            if (already)
                return result;

            return await CreditAvailableAsync(
                userId,
                amount,
                StoreCreditTransactionType.GiftCardRedeem,
                giftCardId: giftCardId,
                topUpId: null,
                orderId: null,
                returnId: null,
                reference);
        }

        public async Task<Result> CreditFromTopUpAsync(int userId, int topUpId, decimal amount, string? reference = null)
        {
            var result = new Result();
            amount = RoundMoney(amount);
            if (amount <= 0)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["StoreCreditAmountInvalid"];
                return result;
            }

            var already = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.CreditTopUpId == topUpId &&
                    x.TransactionType == StoreCreditTransactionType.TopUp);
            if (already)
                return result;

            return await CreditAvailableAsync(
                userId,
                amount,
                StoreCreditTransactionType.TopUp,
                giftCardId: null,
                topUpId: topUpId,
                orderId: null,
                returnId: null,
                reference);
        }

        public async Task<Result> CreditFromOrderReturnAsync(
            int userId,
            int orderId,
            int returnId,
            decimal amount,
            string? reference = null)
        {
            var result = new Result();
            amount = RoundMoney(amount);
            if (amount <= 0)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["StoreCreditAmountInvalid"];
                return result;
            }

            var already = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.OrderReturnRequestId == returnId &&
                    x.TransactionType == StoreCreditTransactionType.OrderReturnCredit);
            if (already)
                return result;

            return await CreditAvailableAsync(
                userId,
                amount,
                StoreCreditTransactionType.OrderReturnCredit,
                giftCardId: null,
                topUpId: null,
                orderId: orderId,
                returnId: returnId,
                reference ?? $"order-return:{returnId}");
        }

        public async Task<Result> ReserveForOrderAsync(int userId, int orderId, decimal amount)
        {
            var result = new Result();
            amount = RoundMoney(amount);
            if (amount <= 0)
                return result;

            var alreadyReserved = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == StoreCreditTransactionType.Reserve);
            if (alreadyReserved)
                return result;

            var alreadyCaptured = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == StoreCreditTransactionType.Capture);
            if (alreadyCaptured)
                return result;

            var account = await GetOrCreateAccountEntityAsync(userId);
            if (account.AvailableBalance < amount)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["StoreCreditInsufficient"];
                return result;
            }

            account.AvailableBalance = RoundMoney(account.AvailableBalance - amount);
            account.ReservedBalance = RoundMoney(account.ReservedBalance + amount);
            account.UpdatedOnUtc = DateTime.UtcNow;

            var tx = new StoreCreditTransaction
            {
                StoreCreditAccountId = account.Id,
                TransactionType = StoreCreditTransactionType.Reserve,
                Amount = amount,
                AvailableBalanceAfter = account.AvailableBalance,
                ReservedBalanceAfter = account.ReservedBalance,
                OrderId = orderId,
                Reference = $"order-reserve:{orderId}",
                CreatedOnUtc = DateTime.UtcNow,
            };

            _commandRepository.Update(account);
            await _commandRepository.InsertAsync(tx);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result> CaptureForOrderAsync(int userId, int orderId)
        {
            var result = new Result();

            var alreadyCaptured = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == StoreCreditTransactionType.Capture);
            if (alreadyCaptured)
                return result;

            var alreadyReleased = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == StoreCreditTransactionType.Release);
            if (alreadyReleased)
                return result;

            var reserve = await _queryRepository.Table<StoreCreditTransaction>()
                .FirstOrDefaultAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == StoreCreditTransactionType.Reserve);
            if (reserve is null)
                return result;

            var amount = RoundMoney(reserve.Amount);
            // Settle the exact account that made the reservation even if the shop changed currency.
            var account = await _queryRepository.Table<StoreCreditAccount>()
                .SingleAsync(a => a.Id == reserve.StoreCreditAccountId && a.UserId == userId);
            if (account.ReservedBalance < amount)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["StoreCreditInsufficient"];
                return result;
            }

            account.ReservedBalance = RoundMoney(account.ReservedBalance - amount);
            account.UpdatedOnUtc = DateTime.UtcNow;

            var tx = new StoreCreditTransaction
            {
                StoreCreditAccountId = account.Id,
                TransactionType = StoreCreditTransactionType.Capture,
                Amount = amount,
                AvailableBalanceAfter = account.AvailableBalance,
                ReservedBalanceAfter = account.ReservedBalance,
                OrderId = orderId,
                Reference = $"order-capture:{orderId}",
                CreatedOnUtc = DateTime.UtcNow,
            };

            _commandRepository.Update(account);
            await _commandRepository.InsertAsync(tx);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result> ReleaseForOrderAsync(int userId, int orderId)
        {
            var result = new Result();

            var alreadyReleased = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == StoreCreditTransactionType.Release);
            if (alreadyReleased)
                return result;

            var alreadyCaptured = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == StoreCreditTransactionType.Capture);
            if (alreadyCaptured)
                return result;

            var reserve = await _queryRepository.Table<StoreCreditTransaction>()
                .FirstOrDefaultAsync(x =>
                    x.OrderId == orderId &&
                    x.TransactionType == StoreCreditTransactionType.Reserve);
            if (reserve is null)
                return result;

            var amount = RoundMoney(reserve.Amount);
            // Settle the exact account that made the reservation even if the shop changed currency.
            var account = await _queryRepository.Table<StoreCreditAccount>()
                .SingleAsync(a => a.Id == reserve.StoreCreditAccountId && a.UserId == userId);
            if (account.ReservedBalance < amount)
            {
                // Still restore available; clamp reserved to zero to avoid stuck state.
                amount = RoundMoney(Math.Min(amount, account.ReservedBalance));
            }

            account.ReservedBalance = RoundMoney(Math.Max(0, account.ReservedBalance - amount));
            account.AvailableBalance = RoundMoney(account.AvailableBalance + amount);
            account.UpdatedOnUtc = DateTime.UtcNow;

            var tx = new StoreCreditTransaction
            {
                StoreCreditAccountId = account.Id,
                TransactionType = StoreCreditTransactionType.Release,
                Amount = amount,
                AvailableBalanceAfter = account.AvailableBalance,
                ReservedBalanceAfter = account.ReservedBalance,
                OrderId = orderId,
                Reference = $"order-release:{orderId}",
                CreatedOnUtc = DateTime.UtcNow,
            };

            _commandRepository.Update(account);
            await _commandRepository.InsertAsync(tx);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result> ReserveForWithdrawalAsync(int userId, int withdrawalId, decimal amount)
        {
            var result = new Result();
            amount = RoundMoney(amount);
            if (amount <= 0)
                return result;

            var alreadyReserved = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.CreditWithdrawalRequestId == withdrawalId &&
                    x.TransactionType == StoreCreditTransactionType.WithdrawReserve);
            if (alreadyReserved)
                return result;

            var alreadyCaptured = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.CreditWithdrawalRequestId == withdrawalId &&
                    x.TransactionType == StoreCreditTransactionType.WithdrawCapture);
            if (alreadyCaptured)
                return result;

            var account = await GetOrCreateAccountEntityAsync(userId);
            if (account.AvailableBalance < amount)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["StoreCreditInsufficient"];
                return result;
            }

            account.AvailableBalance = RoundMoney(account.AvailableBalance - amount);
            account.ReservedBalance = RoundMoney(account.ReservedBalance + amount);
            account.UpdatedOnUtc = DateTime.UtcNow;

            var tx = new StoreCreditTransaction
            {
                StoreCreditAccountId = account.Id,
                TransactionType = StoreCreditTransactionType.WithdrawReserve,
                Amount = amount,
                AvailableBalanceAfter = account.AvailableBalance,
                ReservedBalanceAfter = account.ReservedBalance,
                CreditWithdrawalRequestId = withdrawalId,
                Reference = $"withdraw-reserve:{withdrawalId}",
                CreatedOnUtc = DateTime.UtcNow,
            };

            _commandRepository.Update(account);
            await _commandRepository.InsertAsync(tx);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result> CaptureForWithdrawalAsync(int userId, int withdrawalId)
        {
            var result = new Result();

            var alreadyCaptured = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.CreditWithdrawalRequestId == withdrawalId &&
                    x.TransactionType == StoreCreditTransactionType.WithdrawCapture);
            if (alreadyCaptured)
                return result;

            var alreadyReleased = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.CreditWithdrawalRequestId == withdrawalId &&
                    x.TransactionType == StoreCreditTransactionType.WithdrawRelease);
            if (alreadyReleased)
                return result;

            var reserve = await _queryRepository.Table<StoreCreditTransaction>()
                .FirstOrDefaultAsync(x =>
                    x.CreditWithdrawalRequestId == withdrawalId &&
                    x.TransactionType == StoreCreditTransactionType.WithdrawReserve);
            if (reserve is null)
                return result;

            var amount = RoundMoney(reserve.Amount);
            // Settle the exact account that made the reservation even if the shop changed currency.
            var account = await _queryRepository.Table<StoreCreditAccount>()
                .SingleAsync(a => a.Id == reserve.StoreCreditAccountId && a.UserId == userId);
            if (account.ReservedBalance < amount)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["StoreCreditInsufficient"];
                return result;
            }

            account.ReservedBalance = RoundMoney(account.ReservedBalance - amount);
            account.UpdatedOnUtc = DateTime.UtcNow;

            var tx = new StoreCreditTransaction
            {
                StoreCreditAccountId = account.Id,
                TransactionType = StoreCreditTransactionType.WithdrawCapture,
                Amount = amount,
                AvailableBalanceAfter = account.AvailableBalance,
                ReservedBalanceAfter = account.ReservedBalance,
                CreditWithdrawalRequestId = withdrawalId,
                Reference = $"withdraw-capture:{withdrawalId}",
                CreatedOnUtc = DateTime.UtcNow,
            };

            _commandRepository.Update(account);
            await _commandRepository.InsertAsync(tx);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result> ReleaseForWithdrawalAsync(int userId, int withdrawalId)
        {
            var result = new Result();

            var alreadyReleased = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.CreditWithdrawalRequestId == withdrawalId &&
                    x.TransactionType == StoreCreditTransactionType.WithdrawRelease);
            if (alreadyReleased)
                return result;

            var alreadyCaptured = await _queryRepository.Table<StoreCreditTransaction>()
                .AnyAsync(x =>
                    x.CreditWithdrawalRequestId == withdrawalId &&
                    x.TransactionType == StoreCreditTransactionType.WithdrawCapture);
            if (alreadyCaptured)
                return result;

            var reserve = await _queryRepository.Table<StoreCreditTransaction>()
                .FirstOrDefaultAsync(x =>
                    x.CreditWithdrawalRequestId == withdrawalId &&
                    x.TransactionType == StoreCreditTransactionType.WithdrawReserve);
            if (reserve is null)
                return result;

            var amount = RoundMoney(reserve.Amount);
            // Settle the exact account that made the reservation even if the shop changed currency.
            var account = await _queryRepository.Table<StoreCreditAccount>()
                .SingleAsync(a => a.Id == reserve.StoreCreditAccountId && a.UserId == userId);
            if (account.ReservedBalance < amount)
                amount = RoundMoney(Math.Min(amount, account.ReservedBalance));

            account.ReservedBalance = RoundMoney(Math.Max(0, account.ReservedBalance - amount));
            account.AvailableBalance = RoundMoney(account.AvailableBalance + amount);
            account.UpdatedOnUtc = DateTime.UtcNow;

            var tx = new StoreCreditTransaction
            {
                StoreCreditAccountId = account.Id,
                TransactionType = StoreCreditTransactionType.WithdrawRelease,
                Amount = amount,
                AvailableBalanceAfter = account.AvailableBalance,
                ReservedBalanceAfter = account.ReservedBalance,
                CreditWithdrawalRequestId = withdrawalId,
                Reference = $"withdraw-release:{withdrawalId}",
                CreatedOnUtc = DateTime.UtcNow,
            };

            _commandRepository.Update(account);
            await _commandRepository.InsertAsync(tx);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result<CreditWithdrawalRequestModel>> CreateWithdrawalAsync(
            int userId,
            CreateCreditWithdrawalRequest request)
        {
            var result = new Result<CreditWithdrawalRequestModel>();
            // The existing bank payout workflow only supports toman withdrawals.
            if (_gateway.Settings.Unit != CurrencyType.Toman)
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _localizer["WithdrawalRequiresToman"] };
            if (!_gateway.Wallet.Withdrawal.Enabled)
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _localizer["WalletActionUnavailable"] };
            var amount = request.Amount;
            if (!_gateway.Wallet.Withdrawal.Accepts(amount))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["CreditWithdrawalAmountInvalid"];
                return result;
            }

            var holder = (request.AccountHolderName ?? string.Empty).Trim();
            var ibanOrCard = (request.IbanOrCard ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(holder) || string.IsNullOrWhiteSpace(ibanOrCard))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["CreditWithdrawalDetailsRequired"];
                return result;
            }

            var account = await GetOrCreateAccountEntityAsync(userId);
            if (account.AvailableBalance < amount)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["StoreCreditInsufficient"];
                return result;
            }

            var entity = new CreditWithdrawalRequest
            {
                UserId = userId,
                Amount = amount,
                Status = CreditWithdrawalStatus.Requested,
                AccountHolderName = holder,
                BankName = string.IsNullOrWhiteSpace(request.BankName) ? null : request.BankName.Trim(),
                IbanOrCard = ibanOrCard,
                CustomerNote = string.IsNullOrWhiteSpace(request.CustomerNote) ? null : request.CustomerNote.Trim(),
                CreatedOnUtc = DateTime.UtcNow,
            };

            await _commandRepository.InsertAsync(entity);
            await _commandRepository.SaveChangesAsync();

            var reserve = await ReserveForWithdrawalAsync(userId, entity.Id, amount);
            if (reserve.Status != ResultStatusEnum.Succeeded)
            {
                entity.Status = CreditWithdrawalStatus.Rejected;
                entity.AdminNote = "Auto-rejected: reserve failed";
                entity.ProcessedOnUtc = DateTime.UtcNow;
                _commandRepository.Update(entity);
                await _commandRepository.SaveChangesAsync();
                result.Status = reserve.Status;
                result.Message = reserve.Message;
                return result;
            }

            result.Data = await MapWithdrawalAsync(entity.Id);
            return result;
        }

        public async Task<Result<List<CreditWithdrawalRequestModel>>> GetMyWithdrawalsAsync(int userId, int take = 50)
        {
            var result = new Result<List<CreditWithdrawalRequestModel>>();
            take = Math.Clamp(take, 1, 100);
            result.Data = await QueryWithdrawalModels()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedOnUtc)
                .Take(take)
                .ToListAsync();
            return result;
        }

        public async Task<Result<CreditWithdrawalRequestModel>> GetMyWithdrawalByIdAsync(int userId, int withdrawalId)
        {
            var result = new Result<CreditWithdrawalRequestModel>();
            var row = await QueryWithdrawalModels()
                .FirstOrDefaultAsync(x => x.Id == withdrawalId && x.UserId == userId);
            if (row is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["CreditWithdrawalNotFound"];
                return result;
            }

            result.Data = row;
            return result;
        }

        public async Task<Result<PaginatedList<CreditWithdrawalRequestModel>>> GetAdminWithdrawalListAsync(
            GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<CreditWithdrawalRequestModel>>();
            result.Data = await QueryWithdrawalModels()
                .OrderByDescending(x => x.Id)
                .ToPaginatedListAsync(dataGrid, new[]
                {
                    "UserName",
                    "UserEmail",
                    "IbanOrCard",
                    "PayoutReference",
                });
            return result;
        }

        public async Task<Result<CreditWithdrawalRequestModel>> GetAdminWithdrawalByIdAsync(int withdrawalId)
        {
            var result = new Result<CreditWithdrawalRequestModel>();
            var row = await QueryWithdrawalModels()
                .FirstOrDefaultAsync(x => x.Id == withdrawalId);
            if (row is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["CreditWithdrawalNotFound"];
                return result;
            }

            result.Data = row;
            return result;
        }

        public async Task<Result<AdminUserPaymentAccountsModel>> GetAdminUserPaymentAccountsAsync(
            int userId,
            int take = 50)
        {
            var result = new Result<AdminUserPaymentAccountsModel>();
            take = Math.Clamp(take, 1, 100);

            var user = await _queryRepository.Table<User>()
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new {u.Id, u.Name, u.Email})
                .FirstOrDefaultAsync();

            if (user is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["UserNotFound"];
                return result;
            }

            var paidStatuses = new[]
            {
                PaymentStatus.Paid,
                PaymentStatus.Authorized,
                PaymentStatus.PartiallyRefunded,
                PaymentStatus.Refunded,
            };

            var payments = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                .AsNoTracking()
                .Where(payment =>
                    payment.UserId == userId
                    && !payment.Deleted
                    && payment.Status != null
                    && paidStatuses.Contains(payment.Status.Value))
                .OrderByDescending(p => p.PaymentDateUtc ?? p.CreatedOnUtc)
                .ThenByDescending(p => p.Id)
                .Take(take)
                .Select(payment => new AdminUserPaymentAccountModel
                {
                    CurrencyType = payment.Order != null ? payment.Order.UserCurrencyType :
                        payment.CreditTopUp != null ? payment.CreditTopUp.CurrencyType :
                        payment.GiftCardPurchase != null ? payment.GiftCardPurchase.CurrencyType : CurrencyType.None,
                    Purpose = payment.Purpose,
                    Id = payment.Id,
                    OrderId = payment.OrderId,
                    CreditTopUpId = payment.CreditTopUpId,
                    GiftCardPurchaseId = payment.GiftCardPurchaseId,
                    Amount = payment.Amount,
                    Status = payment.Status,
                    MaskedCreditCardNumber = payment.MaskedCreditCardNumber,
                    PaymentTrackingCode = payment.PaymentTrackingCode,
                    PaymentDateUtc = payment.PaymentDateUtc,
                    CreatedOnUtc = payment.CreatedOnUtc,
                })
                .ToListAsync();

            var withdrawals = await QueryWithdrawalModels()
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.Id)
                .Take(take)
                .ToListAsync();

            result.Data = new AdminUserPaymentAccountsModel
            {
                UserId = user.Id,
                UserName = user.Name,
                UserEmail = user.Email,
                Payments = payments,
                Withdrawals = withdrawals,
            };
            return result;
        }

        public async Task<Result<CreditWithdrawalRequestModel>> RejectWithdrawalAsync(
            int adminUserId,
            RejectCreditWithdrawalRequest request)
        {
            var result = new Result<CreditWithdrawalRequestModel>();
            var entity = await _queryRepository.Table<CreditWithdrawalRequest>()
                .FirstOrDefaultAsync(x => x.Id == request.WithdrawalId);
            if (entity is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["CreditWithdrawalNotFound"];
                return result;
            }

            if (entity.Status != CreditWithdrawalStatus.Requested)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["CreditWithdrawalNotPending"];
                return result;
            }

            var release = await ReleaseForWithdrawalAsync(entity.UserId, entity.Id);
            if (release.Status != ResultStatusEnum.Succeeded)
            {
                result.Status = release.Status;
                result.Message = release.Message;
                return result;
            }

            entity.Status = CreditWithdrawalStatus.Rejected;
            entity.AdminNote = string.IsNullOrWhiteSpace(request.AdminNote) ? null : request.AdminNote.Trim();
            entity.ProcessedOnUtc = DateTime.UtcNow;
            entity.ProcessedByUserId = adminUserId;
            _commandRepository.Update(entity);
            await _commandRepository.SaveChangesAsync();

            result.Data = await MapWithdrawalAsync(entity.Id);
            return result;
        }

        public async Task<Result<CreditWithdrawalRequestModel>> MarkWithdrawalPaidAsync(
            int adminUserId,
            MarkCreditWithdrawalPaidRequest request)
        {
            var result = new Result<CreditWithdrawalRequestModel>();
            var entity = await _queryRepository.Table<CreditWithdrawalRequest>()
                .FirstOrDefaultAsync(x => x.Id == request.WithdrawalId);
            if (entity is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["CreditWithdrawalNotFound"];
                return result;
            }

            if (entity.Status != CreditWithdrawalStatus.Requested)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["CreditWithdrawalNotPending"];
                return result;
            }

            var capture = await CaptureForWithdrawalAsync(entity.UserId, entity.Id);
            if (capture.Status != ResultStatusEnum.Succeeded)
            {
                result.Status = capture.Status;
                result.Message = capture.Message;
                return result;
            }

            entity.Status = CreditWithdrawalStatus.Paid;
            entity.PayoutReference = string.IsNullOrWhiteSpace(request.PayoutReference)
                ? null
                : request.PayoutReference.Trim();
            entity.AdminNote = string.IsNullOrWhiteSpace(request.AdminNote) ? null : request.AdminNote.Trim();
            entity.ProcessedOnUtc = DateTime.UtcNow;
            entity.ProcessedByUserId = adminUserId;
            _commandRepository.Update(entity);
            await _commandRepository.SaveChangesAsync();

            result.Data = await MapWithdrawalAsync(entity.Id);
            return result;
        }

        private async Task<Result> CreditAvailableAsync(
            int userId,
            decimal amount,
            StoreCreditTransactionType type,
            int? giftCardId,
            int? topUpId,
            int? orderId,
            int? returnId,
            string? reference)
        {
            var result = new Result();
            // Use the original purchase currency for delayed callbacks and refunds.
            var currency = topUpId.HasValue
                ? await _queryRepository.Table<CreditTopUp>().Where(t => t.Id == topUpId && t.UserId == userId)
                    .Select(t => t.CurrencyType).SingleAsync()
                : orderId.HasValue
                    ? await _queryRepository.Table<Ecommerce.Core.Domain.Order>().Where(o => o.Id == orderId && o.UserId == userId)
                        .Select(o => o.UserCurrencyType).SingleAsync()
                    : _gateway.Settings.Unit;
            var account = await GetOrCreateAccountEntityAsync(userId, currency);

            account.AvailableBalance = RoundMoney(account.AvailableBalance + amount);
            account.UpdatedOnUtc = DateTime.UtcNow;

            var tx = new StoreCreditTransaction
            {
                StoreCreditAccountId = account.Id,
                TransactionType = type,
                Amount = amount,
                AvailableBalanceAfter = account.AvailableBalance,
                ReservedBalanceAfter = account.ReservedBalance,
                GiftCardId = giftCardId,
                CreditTopUpId = topUpId,
                OrderId = orderId,
                OrderReturnRequestId = returnId,
                Reference = reference,
                CreatedOnUtc = DateTime.UtcNow,
            };

            _commandRepository.Update(account);
            await _commandRepository.InsertAsync(tx);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        private IQueryable<CreditWithdrawalRequestModel> QueryWithdrawalModels() =>
            from w in _queryRepository.Table<CreditWithdrawalRequest>()
            join user in _queryRepository.Table<User>() on w.UserId equals user.Id
            select new CreditWithdrawalRequestModel
            {
                Id = w.Id,
                UserId = w.UserId,
                UserName = user.Name,
                UserEmail = user.Email,
                UserAvatar = user.Avatar,
                Amount = w.Amount,
                Status = w.Status,
                AccountHolderName = w.AccountHolderName,
                BankName = w.BankName,
                IbanOrCard = w.IbanOrCard,
                CustomerNote = w.CustomerNote,
                AdminNote = w.AdminNote,
                PayoutReference = w.PayoutReference,
                CreatedOnUtc = w.CreatedOnUtc,
                ProcessedOnUtc = w.ProcessedOnUtc,
            };

        private async Task<CreditWithdrawalRequestModel?> MapWithdrawalAsync(int id) =>
            await QueryWithdrawalModels().FirstOrDefaultAsync(x => x.Id == id);

        private async Task<StoreCreditAccount> GetOrCreateAccountEntityAsync(int userId, CurrencyType? currency = null)
        {
            var unit = currency ?? _gateway.Settings.Unit;
            var account = await _queryRepository.Table<StoreCreditAccount>()
                .FirstOrDefaultAsync(x => x.UserId == userId && x.CurrencyType == unit);

            if (account is not null)
                return account;

            var now = DateTime.UtcNow;
            account = new StoreCreditAccount
            {
                CurrencyType = unit,
                UserId = userId,
                AvailableBalance = 0,
                ReservedBalance = 0,
                CreatedOnUtc = now,
                UpdatedOnUtc = now,
            };
            await _commandRepository.InsertAsync(account);
            await _commandRepository.SaveChangesAsync();
            return account;
        }

        public async Task<Result<PaginatedList<AdminStoreCreditAccountListModel>>> GetAdminAccountListAsync(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<AdminStoreCreditAccountListModel>>();

            var list = await (
                from a in _queryRepository.Table<StoreCreditAccount>().Where(a => a.CurrencyType == _gateway.Settings.Unit)
                join user in _queryRepository.Table<User>() on a.UserId equals user.Id
                select new AdminStoreCreditAccountListModel
                {
                    AccountId = a.Id,
                    UserId = a.UserId,
                    UserName = user.Name,
                    UserEmail = user.Email,
                    UserAvatar = user.Avatar,
                    CurrencyType = a.CurrencyType,
                    AvailableBalance = a.AvailableBalance,
                    ReservedBalance = a.ReservedBalance,
                    CreatedOnUtc = a.CreatedOnUtc,
                    UpdatedOnUtc = a.UpdatedOnUtc,
                })
                .OrderByDescending(x => x.UpdatedOnUtc)
                .ToPaginatedListAsync(dataGrid, new[]
                {
                    "UserName",
                    "UserEmail",
                });

            result.Data = list;
            return result;
        }

        public async Task<Result<PaginatedList<AdminCreditTopUpModel>>> GetAdminTopUpListAsync(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<AdminCreditTopUpModel>>();

            var list = await (
                from t in _queryRepository.Table<CreditTopUp>()
                join user in _queryRepository.Table<User>() on t.UserId equals user.Id
                join p in _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    on t.PaymentId equals p.Id into pj
                from p in pj.DefaultIfEmpty()
                select new AdminCreditTopUpModel
                {
                    Id = t.Id,
                    UserId = t.UserId,
                    UserName = user.Name,
                    UserEmail = user.Email,
                    Amount = t.Amount,
                    CurrencyType = t.CurrencyType,
                    PaymentMethodId = p != null ? p.PaymentMethodId : null,
                    PaymentProviderId = p != null ? p.PaymentProviderId : null,
                    PaymentStatusId = t.PaymentStatusId,
                    TransactionTrackingCode = p != null ? p.TransactionTrackingCode : null,
                    PaymentTrackingCode = p != null ? p.PaymentTrackingCode : null,
                    PaymentDateUtc = t.PaymentDateUtc ?? (p != null ? p.PaymentDateUtc : null),
                    CustomerIp = t.CustomerIp,
                    CreatedOnUtc = t.CreatedOnUtc,
                })
                .OrderByDescending(x => x.Id)
                .ToPaginatedListAsync(dataGrid, new[]
                {
                    "UserName",
                    "UserEmail",
                    "PaymentTrackingCode",
                    "TransactionTrackingCode",
                });

            result.Data = list;
            return result;
        }

        public async Task<Result<AdminCreditTopUpModel>> GetAdminTopUpByIdAsync(int topUpId)
        {
            var result = new Result<AdminCreditTopUpModel>();

            var row = await (
                from t in _queryRepository.Table<CreditTopUp>()
                where t.Id == topUpId
                join user in _queryRepository.Table<User>() on t.UserId equals user.Id
                join p in _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    on t.PaymentId equals p.Id into pj
                from p in pj.DefaultIfEmpty()
                select new AdminCreditTopUpModel
                {
                    Id = t.Id,
                    UserId = t.UserId,
                    UserName = user.Name,
                    UserEmail = user.Email,
                    Amount = t.Amount,
                    CurrencyType = t.CurrencyType,
                    PaymentMethodId = p != null ? p.PaymentMethodId : null,
                    PaymentProviderId = p != null ? p.PaymentProviderId : null,
                    PaymentStatusId = t.PaymentStatusId,
                    TransactionTrackingCode = p != null ? p.TransactionTrackingCode : null,
                    PaymentTrackingCode = p != null ? p.PaymentTrackingCode : null,
                    PaymentDateUtc = t.PaymentDateUtc ?? (p != null ? p.PaymentDateUtc : null),
                    CustomerIp = t.CustomerIp,
                    CreatedOnUtc = t.CreatedOnUtc,
                }).FirstOrDefaultAsync();

            if (row is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["CreditTopUpNotFound"];
                return result;
            }

            result.Data = row;
            return result;
        }

        public async Task<Result<AdminStoreCreditAccountModel>> GetAdminAccountByUserIdAsync(int userId, int take = 50)
        {
            var result = new Result<AdminStoreCreditAccountModel>();
            take = Math.Clamp(take, 1, 100);

            var user = await _queryRepository.Table<User>()
                .Where(u => u.Id == userId)
                .Select(u => new {u.Id, u.Name, u.Email, u.Avatar})
                .FirstOrDefaultAsync();

            if (user is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["UserNotFound"];
                return result;
            }

            var account = await _queryRepository.Table<StoreCreditAccount>()
                .FirstOrDefaultAsync(a => a.UserId == userId && a.CurrencyType == _gateway.Settings.Unit);

            var model = new AdminStoreCreditAccountModel
            {
                UserId = user.Id,
                UserName = user.Name,
                UserEmail = user.Email,
                UserAvatar = user.Avatar,
                CurrencyType = account?.CurrencyType ?? _gateway.Settings.Unit,
                AvailableBalance = account?.AvailableBalance ?? 0,
                ReservedBalance = account?.ReservedBalance ?? 0,
                AccountId = account?.Id,
                CreatedOnUtc = account?.CreatedOnUtc,
                UpdatedOnUtc = account?.UpdatedOnUtc,
            };

            if (account is not null)
            {
                model.Transactions = await _queryRepository.Table<StoreCreditTransaction>()
                    .Where(x => x.StoreCreditAccountId == account.Id)
                    .OrderByDescending(x => x.CreatedOnUtc)
                    .Take(take)
                    .Select(x => new StoreCreditTransactionModel
                    {
                        Id = x.Id,
                        TransactionType = x.TransactionType,
                        Amount = x.Amount,
                        AvailableBalanceAfter = x.AvailableBalanceAfter,
                        ReservedBalanceAfter = x.ReservedBalanceAfter,
                        GiftCardId = x.GiftCardId,
                        CreditTopUpId = x.CreditTopUpId,
                        OrderId = x.OrderId,
                        OrderReturnRequestId = x.OrderReturnRequestId,
                        CreditWithdrawalRequestId = x.CreditWithdrawalRequestId,
                        Reference = x.Reference,
                        CreatedOnUtc = x.CreatedOnUtc,
                    })
                    .ToListAsync();
            }

            model.TopUps = await (
                from t in _queryRepository.Table<CreditTopUp>()
                where t.UserId == userId
                join userRow in _queryRepository.Table<User>() on t.UserId equals userRow.Id
                join p in _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    on t.PaymentId equals p.Id into pj
                from p in pj.DefaultIfEmpty()
                orderby t.CreatedOnUtc descending
                select new AdminCreditTopUpModel
                {
                    Id = t.Id,
                    UserId = t.UserId,
                    UserName = userRow.Name,
                    UserEmail = userRow.Email,
                    Amount = t.Amount,
                    CurrencyType = t.CurrencyType,
                    PaymentMethodId = p != null ? p.PaymentMethodId : null,
                    PaymentProviderId = p != null ? p.PaymentProviderId : null,
                    PaymentStatusId = t.PaymentStatusId,
                    TransactionTrackingCode = p != null ? p.TransactionTrackingCode : null,
                    PaymentTrackingCode = p != null ? p.PaymentTrackingCode : null,
                    PaymentDateUtc = t.PaymentDateUtc ?? (p != null ? p.PaymentDateUtc : null),
                    CustomerIp = t.CustomerIp,
                    CreatedOnUtc = t.CreatedOnUtc,
                })
                .Take(take)
                .ToListAsync();

            result.Data = model;
            return result;
        }

        private static StoreCreditAccountModel Map(StoreCreditAccount account) => new()
        {
            CurrencyType = account.CurrencyType,
            UserId = account.UserId,
            AvailableBalance = account.AvailableBalance,
            ReservedBalance = account.ReservedBalance,
        };

        private async Task EnrichTransactionDetailsAsync(List<StoreCreditTransactionModel> items)
        {
            if (items.Count == 0) return;

            var topUpIds = items
                .Where(x => x.CreditTopUpId.HasValue)
                .Select(x => x.CreditTopUpId!.Value)
                .Distinct()
                .ToList();
            var giftCardIds = items
                .Where(x => x.GiftCardId.HasValue)
                .Select(x => x.GiftCardId!.Value)
                .Distinct()
                .ToList();
            var returnIds = items
                .Where(x => x.OrderReturnRequestId.HasValue)
                .Select(x => x.OrderReturnRequestId!.Value)
                .Distinct()
                .ToList();
            var withdrawalIds = items
                .Where(x => x.CreditWithdrawalRequestId.HasValue)
                .Select(x => x.CreditWithdrawalRequestId!.Value)
                .Distinct()
                .ToList();

            var topUps = topUpIds.Count == 0
                ? new Dictionary<int, CreditTopUp>()
                : await _queryRepository.Table<CreditTopUp>()
                    .Where(x => topUpIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id);

            var topUpPaymentIds = topUps.Values
                .Where(t => t.PaymentId.HasValue)
                .Select(t => t.PaymentId!.Value)
                .Distinct()
                .ToList();
            var topUpPayments = topUpPaymentIds.Count == 0
                ? new Dictionary<int, Ecommerce.Core.Domain.Payment>()
                : await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    .Where(x => topUpPaymentIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id);

            var giftCards = giftCardIds.Count == 0
                ? new Dictionary<int, GiftCard>()
                : await _queryRepository.Table<GiftCard>()
                    .Where(x => giftCardIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id);

            var returns = returnIds.Count == 0
                ? new Dictionary<int, OrderReturnRequest>()
                : await _queryRepository.Table<OrderReturnRequest>()
                    .Where(x => returnIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id);

            var withdrawals = withdrawalIds.Count == 0
                ? new Dictionary<int, CreditWithdrawalRequest>()
                : await _queryRepository.Table<CreditWithdrawalRequest>()
                    .Where(x => withdrawalIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id);

            foreach (var item in items)
            {
                if (item.CreditTopUpId is int topUpId && topUps.TryGetValue(topUpId, out var topUp))
                {
                    item.TopUpPaymentStatusId = topUp.PaymentStatusId;
                    item.TopUpPaymentDateUtc = topUp.PaymentDateUtc;
                    if (topUp.PaymentId is int payId && topUpPayments.TryGetValue(payId, out var pay))
                    {
                        item.TopUpPaymentTrackingCode = pay.PaymentTrackingCode;
                        item.TopUpTransactionTrackingCode = pay.TransactionTrackingCode;
                        item.TopUpPaymentDateUtc ??= pay.PaymentDateUtc;
                    }
                }

                if (item.GiftCardId is int giftCardId && giftCards.TryGetValue(giftCardId, out var giftCard))
                {
                    item.GiftCardCode = giftCard.Code;
                    item.GiftCardInitialValue = giftCard.InitialValue;
                }

                if (item.OrderReturnRequestId is int returnId && returns.TryGetValue(returnId, out var ret))
                {
                    item.ReturnStatus = ret.Status;
                    item.ReturnRequestedAmount = ret.RequestedAmount;
                    item.ReturnApprovedAmount = ret.ApprovedAmount;
                    item.ReturnReason = ret.Reason;
                    item.ReturnAdminNote = ret.AdminNote;
                }

                if (item.CreditWithdrawalRequestId is int withdrawalId &&
                    withdrawals.TryGetValue(withdrawalId, out var withdrawal))
                {
                    item.WithdrawalStatus = withdrawal.Status;
                    item.WithdrawalAccountHolderName = withdrawal.AccountHolderName;
                    item.WithdrawalBankName = withdrawal.BankName;
                    item.WithdrawalIbanOrCard = withdrawal.IbanOrCard;
                    item.WithdrawalAdminNote = withdrawal.AdminNote;
                    item.WithdrawalPayoutReference = withdrawal.PayoutReference;
                    item.WithdrawalProcessedOnUtc = withdrawal.ProcessedOnUtc;
                }
            }
        }

        private static decimal RoundMoney(decimal value) =>
            Math.Round(value, 4, MidpointRounding.AwayFromZero);
    }
}
