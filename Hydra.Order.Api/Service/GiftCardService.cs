using Hydra.Kernel.Enums;
using System.Security.Cryptography;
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
using Hydra.Order.Core.Models.GiftCard;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Hydra.Order.Api.Services
{
    /// <summary>
    /// Gift-card product: create via direct payment only. Issues a code after paid confirm.
    /// Redeem lives on <see cref="ICreditService"/> (funds the wallet).
    /// </summary>
    public class GiftCardService : IGiftCardService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly CheckoutGateway _gateway;
        private readonly IPaymentService _paymentService;
        private readonly IAdminNotificationService _adminNotificationService;
        private readonly ICustomerNotificationService _customerNotificationService;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public GiftCardService(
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

        public async Task<Result<PrepareGiftCardPaymentModel>> PurchaseAsync(int userId, PurchaseGiftCardRequest request)
        {
            var result = new Result<PrepareGiftCardPaymentModel>();
            // Validate the active route before creating a pending purchase.
            if (_gateway.Provider is not { } provider || request.CurrencyType != _gateway.Settings.Unit ||
                (request.PaymentProviderId.HasValue && request.PaymentProviderId != provider))
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _localizer["OnlinePaymentsUnavailable"] };

            var amount = request.Amount;
            if (!_gateway.Wallet.GiftCard.Enabled ||
                (!_gateway.Wallet.AllowEmailDelivery && !string.IsNullOrWhiteSpace(request.RecipientEmail)))
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _localizer["WalletActionUnavailable"] };
            if (!_gateway.Wallet.GiftCard.Accepts(amount))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["GiftCardAmountOutOfRange"];
                return result;
            }

            var purchase = new GiftCardPurchase
            {
                UserId = userId,
                Amount = amount,
                CurrencyType = _gateway.Settings.Unit,
                PaymentStatusId = PaymentStatus.Pending,
                RecipientEmail = string.IsNullOrWhiteSpace(request.RecipientEmail)
                    ? null
                    : request.RecipientEmail.Trim(),
                RecipientMessage = string.IsNullOrWhiteSpace(request.RecipientMessage)
                    ? null
                    : request.RecipientMessage.Trim(),
                CustomerIp = request.CustomerIp ?? string.Empty,
                CreatedOnUtc = DateTime.UtcNow,
            };

            await _commandRepository.InsertAsync(purchase);
            await _commandRepository.SaveChangesAsync();

            var user = await _queryRepository.Table<User>().FirstOrDefaultAsync(u => u.Id == userId);
            var paymentResult = await _paymentService.PreparePaymentAsync(
                userId,
                amount,
                user?.PhoneNumber,
                user?.Email,
                provider,
                PaymentPurpose.GiftCardPurchase,
                giftCardPurchaseId: purchase.Id);

            if (!paymentResult.Succeeded)
            {
                purchase.PaymentStatusId = PaymentStatus.Failed;
                _commandRepository.Update(purchase);
                await _commandRepository.SaveChangesAsync();
                result.Status = paymentResult.Status;
                result.Message = paymentResult.Message;
                result.Errors = paymentResult.Errors;
                result.Data = new PrepareGiftCardPaymentModel { PurchaseId = purchase.Id, Amount = amount };
                return result;
            }

            purchase.PaymentId = paymentResult.Data!.PaymentId;
            purchase.PaymentStatusId = PaymentStatus.Pending;
            _commandRepository.Update(purchase);
            await _commandRepository.SaveChangesAsync();

            result.Data = new PrepareGiftCardPaymentModel
            {
                PurchaseId = purchase.Id,
                Amount = amount,
                RedirectUrl = paymentResult.Data.RedirectUrl,
            };
            return result;
        }

        public async Task<Result<VerifyGiftCardPurchaseModel>> ConfirmPurchaseAsync(
            int userId,
            ConfirmGiftCardPurchaseRequest request)
        {
            var result = new Result<VerifyGiftCardPurchaseModel>();

            var verify = await _paymentService.VerifyPayment(
                new ConfirmOrderRequest { Authority = request.Authority },
                PaymentPurpose.GiftCardPurchase, userId);

            if (verify.Data is null || verify.Data.GiftCardPurchaseId is not int purchaseId)
            {
                result.Status = verify.Status == ResultStatusEnum.Succeeded
                    ? ResultStatusEnum.NotFound
                    : verify.Status;
                result.Message = verify.Message ?? _localizer["GiftCardPurchaseNotFound"];
                result.Errors = verify.Errors;
                return result;
            }

            var purchase = await _queryRepository.Table<GiftCardPurchase>()
                .FirstOrDefaultAsync(x => x.Id == purchaseId && x.UserId == userId && x.PaymentId == verify.Data.PaymentId);

            if (purchase is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["GiftCardPurchaseNotFound"];
                return result;
            }

            if (purchase.PaymentStatusId == PaymentStatus.Paid && purchase.IssuedGiftCardId.HasValue)
            {
                var existing = await _queryRepository.Table<GiftCard>()
                    .FirstAsync(g => g.Id == purchase.IssuedGiftCardId.Value);
                result.Data = new VerifyGiftCardPurchaseModel
                {
                    PurchaseId = purchase.Id,
                    Succeeded = true,
                    GiftCard = MapGiftCard(existing, includeFullCode: true),
                    PaymentTrackingCode = verify.Data.PaymentTrackingCode,
                };
                return result;
            }

            if (!verify.Succeeded)
            {
                purchase.PaymentStatusId = PaymentStatus.Failed;
                purchase.PaymentId = verify.Data.PaymentId;
                _commandRepository.Update(purchase);
                await _commandRepository.SaveChangesAsync();
                result.Status = verify.Status;
                result.Message = verify.Message;
                result.Errors = verify.Errors;
                result.Data = new VerifyGiftCardPurchaseModel { PurchaseId = purchase.Id, Succeeded = false };
                return result;
            }

            // A repeated callback cannot issue a second card or credit the same purchase twice.
            using var settlement = await _commandRepository.BeginTransactionAsync();
            var claimed = await _queryRepository.Table<GiftCardPurchase>()
                .Where(x => x.Id == purchase.Id && x.PaymentId == verify.Data.PaymentId && x.PaymentStatusId == PaymentStatus.Pending)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.PaymentStatusId, PaymentStatus.Paid));
            if (claimed != 1)
                return new() { Status = ResultStatusEnum.Failed, Message = _localizer["PaymentAlreadyProcessed"] };

            var giftCard = new GiftCard
            {
                Code = await GenerateUniqueCodeAsync(),
                InitialValue = purchase.Amount,
                RemainingValue = purchase.Amount,
                CurrencyType = purchase.CurrencyType,
                Status = GiftCardStatus.Active,
                PurchasedByUserId = userId,
                PurchaseId = purchase.Id,
                RecipientEmail = purchase.RecipientEmail,
                RecipientMessage = purchase.RecipientMessage,
                ExpiresOnUtc = _gateway.Wallet.ExpirationMonths > 0
                    ? DateTime.UtcNow.AddMonths(_gateway.Wallet.ExpirationMonths)
                    : null,
                CreatedOnUtc = DateTime.UtcNow,
            };

            await _commandRepository.InsertAsync(giftCard);
            await _commandRepository.SaveChangesAsync();

            purchase.IssuedGiftCardId = giftCard.Id;
            purchase.PaymentStatusId = PaymentStatus.Paid;
            purchase.PaymentDateUtc = DateTime.UtcNow;
            purchase.PaymentId = verify.Data.PaymentId;
            _commandRepository.Update(purchase);
            await _commandRepository.SaveChangesAsync();

            settlement.Commit();
            await NotifyGiftCardPurchasedAsync(userId, giftCard, purchase, verify.Data.PaymentTrackingCode);

            result.Data = new VerifyGiftCardPurchaseModel
            {
                PurchaseId = purchase.Id,
                Succeeded = true,
                GiftCard = MapGiftCard(giftCard, includeFullCode: true),
                PaymentTrackingCode = verify.Data.PaymentTrackingCode,
            };
            return result;
        }

        private async Task NotifyGiftCardPurchasedAsync(
            int userId,
            GiftCard giftCard,
            GiftCardPurchase purchase,
            string? paymentTrackingCode)
        {
            var buyer = await _queryRepository.Table<User>()
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);
            var buyerName = FormatUserDisplay(buyer, userId);

            await _adminNotificationService.NotifyAsync(
                AdminNotificationEvent.GiftCardPurchased,
                _localizer["AdminEmailGiftCardPurchasedSubject", giftCard.Id].Value,
                [
                    (_localizer["AdminLabelGiftCardId"].Value, giftCard.Id.ToString()),
                    (_localizer["AdminLabelPurchaseId"].Value, purchase.Id.ToString()),
                    (_localizer["AdminLabelBuyer"].Value, buyerName),
                    (_localizer["AdminLabelEmail"].Value, buyer?.Email ?? "-"),
                    (_localizer["AdminLabelAmount"].Value, giftCard.InitialValue.ToString(giftCard.CurrencyType == CurrencyType.Toman ? "N0" : "N2")),
                    (_localizer["AdminLabelRecipientEmail"].Value, giftCard.RecipientEmail ?? "-"),
                    (_localizer["AdminLabelPaymentRef"].Value, paymentTrackingCode ?? "-"),
                ],
                actorUserId: userId,
                relatedUserId: userId,
                relatedEntityType: "GiftCard",
                relatedEntityId: giftCard.Id);

            await _customerNotificationService.NotifyAsync(
                CustomerNotificationEvent.GiftCardPurchased,
                new CustomerNotificationPayload
                {
                    ToEmail = buyer?.Email,
                    ToPhone = buyer?.PhoneNumber,
                    CustomerName = buyer?.Name,
                    UserId = userId,
                    RelatedEntityType = "GiftCard",
                    RelatedEntityId = giftCard.Id,
                    FinalPrice = giftCard.InitialValue,
                    GiftCardCode = giftCard.Code,
                });

            if (!string.IsNullOrWhiteSpace(giftCard.RecipientEmail) &&
                !string.Equals(giftCard.RecipientEmail.Trim(), buyer?.Email?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                await _customerNotificationService.NotifyAsync(
                    CustomerNotificationEvent.GiftCardReceived,
                    new CustomerNotificationPayload
                    {
                        ToEmail = giftCard.RecipientEmail.Trim(),
                        CustomerName = giftCard.RecipientEmail.Trim(),
                        ActorUserId = userId,
                        ActorDisplayName = buyerName,
                        RelatedEntityType = "GiftCard",
                        RelatedEntityId = giftCard.Id,
                        FinalPrice = giftCard.InitialValue,
                        GiftCardCode = giftCard.Code,
                        RecipientMessage = giftCard.RecipientMessage,
                    });
            }
        }

        private static string FormatUserDisplay(User? user, int userId)
        {
            if (user is null) return $"User #{userId}";
            if (!string.IsNullOrWhiteSpace(user.Name)) return user.Name.Trim();
            if (!string.IsNullOrWhiteSpace(user.Email)) return user.Email.Trim();
            return $"User #{userId}";
        }

        public async Task<Result<GiftCardModel>> GetMyPurchasedByIdAsync(int userId, int giftCardId)
        {
            var result = new Result<GiftCardModel>();
            var giftCard = await _queryRepository.Table<GiftCard>()
                .FirstOrDefaultAsync(g => g.Id == giftCardId && g.PurchasedByUserId == userId);

            if (giftCard is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["GiftCardNotFound"];
                return result;
            }

            result.Data = MapGiftCard(giftCard, includeFullCode: giftCard.Status == GiftCardStatus.Active);
            return result;
        }

        public async Task<Result<List<GiftCardModel>>> GetMyListAsync(int userId, int take = 50)
        {
            var result = new Result<List<GiftCardModel>>();
            take = Math.Clamp(take, 1, 100);

            var cards = await _queryRepository.Table<GiftCard>()
                .Where(g => g.PurchasedByUserId == userId)
                .OrderByDescending(g => g.CreatedOnUtc)
                .Take(take)
                .ToListAsync();

            result.Data = cards
                .Select(g => MapGiftCard(g, includeFullCode: g.Status == GiftCardStatus.Active))
                .ToList();
            return result;
        }

        public async Task<Result<PaginatedList<GiftCardPurchaseModel>>> GetMyPurchasesAsync(
            int userId,
            int pageIndex = 1,
            int pageSize = 10)
        {
            var result = new Result<PaginatedList<GiftCardPurchaseModel>>();
            pageIndex = Math.Max(1, pageIndex);
            pageSize = Math.Clamp(pageSize, 1, 50);

            var query = _queryRepository.Table<GiftCardPurchase>()
                .Include(p => p.IssuedGiftCard)
                .Include(p => p.Payment)
                .Where(p => p.UserId == userId);

            var totalItems = await query.LongCountAsync();

            var rows = await query
                .OrderByDescending(p => p.CreatedOnUtc)
                .ThenByDescending(p => p.Id)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            result.Data = new PaginatedList<GiftCardPurchaseModel>(
                rows.Select(MapPurchase).ToList(),
                totalItems,
                pageIndex,
                pageSize);
            return result;
        }

        public async Task<Result<GiftCardPurchaseModel>> GetMyPurchaseByIdAsync(int userId, int purchaseId)
        {
            var result = new Result<GiftCardPurchaseModel>();
            var purchase = await _queryRepository.Table<GiftCardPurchase>()
                .Include(p => p.IssuedGiftCard)
                .Include(p => p.Payment)
                .FirstOrDefaultAsync(p => p.Id == purchaseId && p.UserId == userId);

            if (purchase is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["GiftCardPurchaseNotFound"];
                return result;
            }

            result.Data = MapPurchase(purchase);
            return result;
        }

        public async Task<Result<int>> GetMyActiveCountAsync(int userId)
        {
            var result = new Result<int>();
            result.Data = await _queryRepository.Table<GiftCard>()
                .CountAsync(g =>
                    g.PurchasedByUserId == userId &&
                    g.Status == GiftCardStatus.Active);
            return result;
        }

        public async Task<Result<PaginatedList<AdminGiftCardModel>>> GetAdminListAsync(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<AdminGiftCardModel>>();

            var list = await (
                from g in _queryRepository.Table<GiftCard>()
                join buyer in _queryRepository.Table<User>() on g.PurchasedByUserId equals buyer.Id
                join purchase in _queryRepository.Table<GiftCardPurchase>() on g.PurchaseId equals (int?)purchase.Id into purchases
                from purchase in purchases.DefaultIfEmpty()
                join pay in _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    on purchase.PaymentId equals pay.Id into pays
                from pay in pays.DefaultIfEmpty()
                join redeemer in _queryRepository.Table<User>() on g.RedeemedByUserId equals (int?)redeemer.Id into redeemers
                from redeemer in redeemers.DefaultIfEmpty()
                select new AdminGiftCardModel
                {
                    Id = g.Id,
                    Code = g.Code,
                    CodeIsMasked = false,
                    InitialValue = g.InitialValue,
                    RemainingValue = g.RemainingValue,
                    CurrencyType = g.CurrencyType,
                    Status = g.Status,
                    PurchasedByUserId = g.PurchasedByUserId,
                    PurchasedByUserName = buyer.Name,
                    PurchasedByUserEmail = buyer.Email,
                    PurchasedByUserAvatar = buyer.Avatar,
                    PurchaseId = g.PurchaseId,
                    PaymentMethodId = pay != null ? pay.PaymentMethodId : null,
                    PaymentProviderId = pay != null ? pay.PaymentProviderId : null,
                    PurchasePaymentStatusId = purchase != null ? purchase.PaymentStatusId : null,
                    PaymentTrackingCode = pay != null ? pay.PaymentTrackingCode : null,
                    TransactionTrackingCode = pay != null ? pay.TransactionTrackingCode : null,
                    PaymentDateUtc = purchase != null
                        ? purchase.PaymentDateUtc ?? (pay != null ? pay.PaymentDateUtc : null)
                        : null,
                    RecipientEmail = g.RecipientEmail,
                    RecipientMessage = g.RecipientMessage,
                    RedeemedByUserId = g.RedeemedByUserId,
                    RedeemedByUserName = redeemer != null ? redeemer.Name : null,
                    RedeemedByUserEmail = redeemer != null ? redeemer.Email : null,
                    RedeemedByUserAvatar = redeemer != null ? redeemer.Avatar : null,
                    RedeemedOnUtc = g.RedeemedOnUtc,
                    ExpiresOnUtc = g.ExpiresOnUtc,
                    CreatedOnUtc = g.CreatedOnUtc,
                })
                .OrderByDescending(x => x.Id)
                .ToPaginatedListAsync(dataGrid, new[]
                {
                    "Code",
                    "PurchasedByUserName",
                    "PurchasedByUserEmail",
                    "RecipientEmail",
                    "PaymentTrackingCode",
                    "TransactionTrackingCode",
                    "RedeemedByUserName",
                    "RedeemedByUserEmail",
                });

            foreach (var item in list.Items)
            {
                item.Code = MaskCode(item.Code);
                item.CodeIsMasked = true;
            }

            result.Data = list;
            return result;
        }

        public async Task<Result<AdminGiftCardModel>> GetAdminByIdAsync(int giftCardId)
        {
            var result = new Result<AdminGiftCardModel>();

            var row = await (
                from g in _queryRepository.Table<GiftCard>()
                where g.Id == giftCardId
                join buyer in _queryRepository.Table<User>() on g.PurchasedByUserId equals buyer.Id
                join purchase in _queryRepository.Table<GiftCardPurchase>() on g.PurchaseId equals (int?)purchase.Id into purchases
                from purchase in purchases.DefaultIfEmpty()
                join pay in _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    on purchase.PaymentId equals pay.Id into pays
                from pay in pays.DefaultIfEmpty()
                join redeemer in _queryRepository.Table<User>() on g.RedeemedByUserId equals (int?)redeemer.Id into redeemers
                from redeemer in redeemers.DefaultIfEmpty()
                select new AdminGiftCardModel
                {
                    Id = g.Id,
                    Code = g.Code,
                    CodeIsMasked = false,
                    InitialValue = g.InitialValue,
                    RemainingValue = g.RemainingValue,
                    CurrencyType = g.CurrencyType,
                    Status = g.Status,
                    PurchasedByUserId = g.PurchasedByUserId,
                    PurchasedByUserName = buyer.Name,
                    PurchasedByUserEmail = buyer.Email,
                    PurchasedByUserAvatar = buyer.Avatar,
                    PurchaseId = g.PurchaseId,
                    PaymentMethodId = pay != null ? pay.PaymentMethodId : null,
                    PaymentProviderId = pay != null ? pay.PaymentProviderId : null,
                    PurchasePaymentStatusId = purchase != null ? purchase.PaymentStatusId : null,
                    PaymentTrackingCode = pay != null ? pay.PaymentTrackingCode : null,
                    TransactionTrackingCode = pay != null ? pay.TransactionTrackingCode : null,
                    PaymentDateUtc = purchase != null
                        ? purchase.PaymentDateUtc ?? (pay != null ? pay.PaymentDateUtc : null)
                        : null,
                    RecipientEmail = g.RecipientEmail,
                    RecipientMessage = g.RecipientMessage,
                    RedeemedByUserId = g.RedeemedByUserId,
                    RedeemedByUserName = redeemer != null ? redeemer.Name : null,
                    RedeemedByUserEmail = redeemer != null ? redeemer.Email : null,
                    RedeemedByUserAvatar = redeemer != null ? redeemer.Avatar : null,
                    RedeemedOnUtc = g.RedeemedOnUtc,
                    ExpiresOnUtc = g.ExpiresOnUtc,
                    CreatedOnUtc = g.CreatedOnUtc,
                }).FirstOrDefaultAsync();

            if (row is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["GiftCardNotFound"];
                return result;
            }

            result.Data = row;
            return result;
        }

        public async Task<Result> DisableByAdminAsync(int giftCardId)
        {
            var result = new Result();
            var giftCard = await _queryRepository.Table<GiftCard>()
                .FirstOrDefaultAsync(g => g.Id == giftCardId);

            if (giftCard is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["GiftCardNotFound"];
                return result;
            }

            if (giftCard.Status != GiftCardStatus.Active)
            {
                result.Status = ResultStatusEnum.IsNotAllowed;
                result.Message = _localizer["GiftCardDisableNotAllowed"];
                return result;
            }

            giftCard.Status = GiftCardStatus.Disabled;
            _commandRepository.Update(giftCard);
            await _commandRepository.SaveChangesAsync();

            result.Message = _localizer["GiftCardDisabledByAdmin"];
            return result;
        }

        public async Task<Result> EnableByAdminAsync(int giftCardId)
        {
            var result = new Result();
            var giftCard = await _queryRepository.Table<GiftCard>()
                .FirstOrDefaultAsync(g => g.Id == giftCardId);

            if (giftCard is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["GiftCardNotFound"];
                return result;
            }

            if (giftCard.Status != GiftCardStatus.Disabled)
            {
                result.Status = ResultStatusEnum.IsNotAllowed;
                result.Message = _localizer["GiftCardEnableNotAllowed"];
                return result;
            }

            if (giftCard.RemainingValue <= 0)
            {
                result.Status = ResultStatusEnum.IsNotAllowed;
                result.Message = _localizer["GiftCardAlreadyRedeemed"];
                return result;
            }

            if (giftCard.ExpiresOnUtc.HasValue && giftCard.ExpiresOnUtc.Value < DateTime.UtcNow)
            {
                giftCard.Status = GiftCardStatus.Expired;
                _commandRepository.Update(giftCard);
                await _commandRepository.SaveChangesAsync();
                result.Status = ResultStatusEnum.IsNotAllowed;
                result.Message = _localizer["GiftCardExpired"];
                return result;
            }

            giftCard.Status = GiftCardStatus.Active;
            _commandRepository.Update(giftCard);
            await _commandRepository.SaveChangesAsync();

            result.Message = _localizer["GiftCardEnabledByAdmin"];
            return result;
        }

        private async Task<string> GenerateUniqueCodeAsync()
        {
            for (var i = 0; i < 20; i++)
            {
                var bytes = RandomNumberGenerator.GetBytes(8);
                var code = Convert.ToHexString(bytes);
                var exists = await _queryRepository.Table<GiftCard>().AnyAsync(g => g.Code == code);
                if (!exists)
                    return code;
            }

            throw new InvalidOperationException("Unable to generate unique gift card code.");
        }

        private static GiftCardModel MapGiftCard(GiftCard giftCard, bool includeFullCode)
        {
            return new GiftCardModel
            {
                Id = giftCard.Id,
                Code = includeFullCode
                    ? giftCard.Code
                    : MaskCode(giftCard.Code),
                InitialValue = giftCard.InitialValue,
                RemainingValue = giftCard.RemainingValue,
                CurrencyType = giftCard.CurrencyType,
                Status = giftCard.Status,
                RecipientEmail = giftCard.RecipientEmail,
                ExpiresOnUtc = giftCard.ExpiresOnUtc,
                CreatedOnUtc = giftCard.CreatedOnUtc,
            };
        }

        private static GiftCardPurchaseModel MapPurchase(GiftCardPurchase purchase)
        {
            var code = purchase.IssuedGiftCard?.Code;
            var includeFull =
                purchase.IssuedGiftCard != null &&
                purchase.IssuedGiftCard.Status == GiftCardStatus.Active;

            return new GiftCardPurchaseModel
            {
                Id = purchase.Id,
                Amount = purchase.Amount,
                CurrencyType = purchase.CurrencyType,
                PaymentMethodId = purchase.Payment?.PaymentMethodId,
                PaymentProviderId = purchase.Payment?.PaymentProviderId,
                PaymentStatusId = purchase.PaymentStatusId,
                TransactionTrackingCode = purchase.Payment?.TransactionTrackingCode,
                PaymentTrackingCode = purchase.Payment?.PaymentTrackingCode,
                PaymentDateUtc = purchase.PaymentDateUtc ?? purchase.Payment?.PaymentDateUtc,
                RecipientEmail = purchase.RecipientEmail,
                IssuedGiftCardId = purchase.IssuedGiftCardId,
                IssuedGiftCardCode = string.IsNullOrEmpty(code)
                    ? null
                    : includeFull
                        ? code
                        : MaskCode(code),
                CreatedOnUtc = purchase.CreatedOnUtc,
            };
        }

        private static string MaskCode(string code)
        {
            if (string.IsNullOrEmpty(code) || code.Length < 4)
                return "****";
            return code[..2] + new string('*', Math.Max(0, code.Length - 4)) + code[^2..];
        }
    }
}
