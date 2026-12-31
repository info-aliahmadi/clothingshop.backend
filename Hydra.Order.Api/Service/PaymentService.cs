using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel;
using Hydra.Kernel.Extension;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Order.Api.Services;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Interfaces.Zarinpal;
using Hydra.Order.Core.Models;
using Hydra.Order.Core.Interfaces.Paypal;
using Hydra.Kernel.Enums;
using Microsoft.EntityFrameworkCore;
using System.Linq.Dynamic.Core;
using PaymentRow = Hydra.Ecommerce.Core.Domain.Payment;
using OrderRow = Hydra.Ecommerce.Core.Domain.Order;
using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;

namespace Hydra.Payment.Api.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IZarinpalClientService _zarinpalClientService;
        private readonly IPaypalClientService _paypal;
        private readonly CheckoutGateway _gateway;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;

        public PaymentService(
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IZarinpalClientService zarinpalClientService,
            IStringLocalizer<SharedResource> sharedlocalizer,
            IPaypalClientService paypal,
            CheckoutGateway gateway)
        {
            _paypal = paypal;
            _gateway = gateway;
            _sharedlocalizer = sharedlocalizer;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _zarinpalClientService = zarinpalClientService;
        }

        /// <summary>Start a payment attempt. Only verified settlement sets the payment date.</summary>
        public async Task<Result<PreparePaymentModel>> PreparePaymentAsync(
            int userId,
            decimal amount,
            string? userMobile,
            string? userEmail,
            PaymentProvider? provider,
            PaymentPurpose purpose,
            int? orderId = null,
            int? creditTopUpId = null,
            int? giftCardPurchaseId = null)
        {
            try
            {
                var target = new PaymentTarget(purpose, orderId, creditTopUpId, giftCardPurchaseId);
                var reference = target.Reference;
                var error = ValidatePreparation(amount, provider, purpose, reference);
                if (error != null) return error;

                var result = await RequestRedirectAsync(provider, reference!, amount, userMobile, userEmail);
                if (!result.Succeeded) return result;

                var pending = CreatePendingPayment(userId, amount, provider, target,
                    result.Data.TransactionTrackingCode);
                await _commandRepository.InsertAsync(pending);
                await _commandRepository.SaveChangesAsync();

                result.Data.PaymentId = pending.Id;
                result.Data.Purpose = purpose;
                result.Data.OrderId = orderId ?? 0;
                result.Data.CreditTopUpId = creditTopUpId;
                result.Data.GiftCardPurchaseId = giftCardPurchaseId;
                return result;
            }
            catch (Exception)
            {
                return new()
                {
                    Status = ResultStatusEnum.ExceptionThrowed,
                    Message = _sharedlocalizer["PaymentPreparationFailed"]
                };
            }
        }

        private Result<PreparePaymentModel>? ValidatePreparation(
            decimal amount, PaymentProvider? provider, PaymentPurpose purpose, string? reference)
        {
            if (amount <= 0)
                return new()
                {
                    Status = ResultStatusEnum.InvalidValidation,
                    Message = _sharedlocalizer["AmountNotValid"],
                    Errors = [new Error(nameof(amount), _sharedlocalizer["AmountNotValid"])]
                };

            // Each gateway explicitly declares which purchases it can handle.
            var supported = provider switch
            {
                PaymentProvider.Zarinpal or PaymentProvider.PayPal => purpose is PaymentPurpose.Order or PaymentPurpose.CreditTopUp or PaymentPurpose.GiftCardPurchase,
                _ => false
            };
            if (_gateway.Provider != provider || !supported) return UnavailableMethod();

            if (reference == null)
                return new()
                {
                    Status = ResultStatusEnum.InvalidValidation,
                    Message = _sharedlocalizer["PaymentReferenceRequired"],
                    Errors = [new Error(nameof(purpose), _sharedlocalizer["PaymentReferenceRequired"])]
                };

            return null;
        }

        // Both gateways return a browser redirect and a lookup key. Neither proves payment.
        private async Task<Result<PreparePaymentModel>> RequestRedirectAsync(
            PaymentProvider? provider, string reference, decimal amount, string? mobile, string? email)
        {
            // Online attempts route only through the explicitly selected processor.
            return provider switch
            {
                PaymentProvider.Zarinpal => await RequestZarinpalRedirectAsync(reference, amount, mobile, email),
                PaymentProvider.PayPal => await RequestPayPalRedirectAsync(reference, amount),
                _ => UnavailableMethod()
            };
        }

        private Result<PreparePaymentModel> UnavailableMethod() => new()
        {
            Status = ResultStatusEnum.InvalidValidation,
            Message = _sharedlocalizer["PaymentMethodUnavailable"]
        };

        private async Task<Result<PreparePaymentModel>> RequestPayPalRedirectAsync(string reference, decimal amount)
        {
            var remote = await _paypal.CreateOrderAsync(amount, _gateway.Settings.Currency, reference);
            return new() { Data = new() { TransactionTrackingCode = remote.Id, RedirectUrl = remote.ApprovalUrl } };
        }

        private async Task<Result<PreparePaymentModel>> RequestZarinpalRedirectAsync(
            string reference, decimal amount, string? mobile, string? email)
        {
            var created = await _zarinpalClientService.CreatePaymentAsync(reference, checked((int)amount), mobile, email);
            if (!created.Succeeded)
                return new() { Status = created.Status, Message = created.Message, Errors = created.Errors };

            return new()
            {
                Data = new()
                {
                    TransactionTrackingCode = created.Data.data.authority,
                    RedirectUrl = created.Data.RedirectUrl
                }
            };
        }

        // A ledger row belongs to exactly one purchase, even when multiple IDs were supplied.
        private static PaymentRow CreatePendingPayment(
            int userId, decimal amount, PaymentProvider? provider, PaymentTarget target, string transactionCode) => new()
        {
            UserId = userId,
            Purpose = target.Purpose,
            OrderId = target.Purpose == PaymentPurpose.Order ? target.OrderId : null,
            CreditTopUpId = target.Purpose == PaymentPurpose.CreditTopUp ? target.CreditTopUpId : null,
            GiftCardPurchaseId = target.Purpose == PaymentPurpose.GiftCardPurchase ? target.GiftCardPurchaseId : null,
            Amount = amount,
            TransactionTrackingCode = transactionCode,
            PaymentTrackingCode = string.Empty,
            PaymentDateUtc = null,
            PaymentMethodId = PaymentMethod.Online,
            PaymentProviderId = provider,
            Status = PaymentStatus.Pending,
            CreatedOnUtc = DateTime.UtcNow,
            CardType = string.Empty,
            CardName = string.Empty,
            CardNumber = string.Empty,
            MaskedCreditCardNumber = string.Empty,
            CardCvv2 = string.Empty,
            CardExpirationMonth = string.Empty,
            CardExpirationYear = string.Empty
        };

        private sealed record PaymentTarget(PaymentPurpose Purpose, int? OrderId, int? CreditTopUpId, int? GiftCardPurchaseId)
        {
            // Prefix non-order IDs to keep references distinct across the three purchase types.
            public string? Reference => Purpose switch
            {
                PaymentPurpose.Order when OrderId is > 0 => OrderId.Value.ToString(),
                PaymentPurpose.CreditTopUp when CreditTopUpId is > 0 => $"credit-topup-{CreditTopUpId}",
                PaymentPurpose.GiftCardPurchase when GiftCardPurchaseId is > 0 => $"gift-card-{GiftCardPurchaseId}",
                _ => null
            };
        }

        /// <summary>Verify the original payment attempt, even if the shop has switched providers.</summary>
        public async Task<Result<VerifyPaymentResultModel>> VerifyPayment(
            ConfirmOrderRequest confirmOrderRequest,
            PaymentPurpose expectedPurpose = PaymentPurpose.Order,
            int? userId = null)
        {
            try
            {
                var payment = await FindAttemptAsync(confirmOrderRequest.Authority, expectedPurpose, userId);
                if (payment == null)
                    return new() { Status = ResultStatusEnum.NotFound, Message = _sharedlocalizer["PaymentNotFound"] };

                if (payment.Status is not (PaymentStatus.Pending or PaymentStatus.Paid or PaymentStatus.CapturePending))
                    return InactiveAttempt();

                if (payment.PaymentMethodId != PaymentMethod.Online) return InactiveAttempt();
                return payment.PaymentProviderId switch
                {
                    PaymentProvider.PayPal => await VerifyPayPalAsync(payment, userId),
                    // Never guess the provider for legacy rows without a recorded method.
                    PaymentProvider.Zarinpal => await VerifyZarinpalAsync(payment, confirmOrderRequest.Authority),
                    _ => InactiveAttempt()
                };
            }
            catch (Exception)
            {
                return new() { Status = ResultStatusEnum.ExceptionThrowed, Message = _sharedlocalizer["PaymentVerificationFailed"] };
            }
        }

        // Unrelated purchases and other customers' payments must look like missing attempts.
        private Task<PaymentRow?> FindAttemptAsync(string authority, PaymentPurpose purpose, int? userId) =>
            _queryRepository.Table<PaymentRow>().FirstOrDefaultAsync(p =>
                p.TransactionTrackingCode == authority && p.Purpose == purpose &&
                (!userId.HasValue || p.UserId == userId) && !p.Deleted);

        private Result<VerifyPaymentResultModel> InactiveAttempt() =>
            new() { Status = ResultStatusEnum.Failed, Message = _sharedlocalizer["PaymentAttemptInactive"] };

        private async Task<Result<VerifyPaymentResultModel>> VerifyZarinpalAsync(PaymentRow payment, string authority)
        {
            // The order workflow also needs the payment ID when Zarinpal rejects verification.
            var result = new Result<VerifyPaymentResultModel> { Data = MapVerifyResult(payment) };
            if (payment.Status == PaymentStatus.Paid) return result;

            try
            {
                var verified = await _zarinpalClientService.VerifyPaymentAsync((int)payment.Amount, authority);
                if (!verified.Succeeded)
                {
                    payment.Status = PaymentStatus.Failed;
                    await SavePaymentAsync(payment);
                    result.Errors = verified.Errors;
                    result.Message = verified.Message;
                    result.Status = verified.Status;
                    return result;
                }

                var receipt = verified.Data.data;
                payment.CardNumber = receipt.card_hash ?? string.Empty;
                payment.MaskedCreditCardNumber = receipt.card_pan ?? string.Empty;
                return await MarkPaidAsync(payment, receipt.ref_id.ToString());
            }
            catch (Exception)
            {
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = _sharedlocalizer["ZarinpalVerificationFailed"];
                return result;
            }
        }

        private async Task<Result<VerifyPaymentResultModel>> VerifyPayPalAsync(PaymentRow payment, int? userId)
        {
            var failure = new Result<VerifyPaymentResultModel>
            {
                Status = ResultStatusEnum.Failed, Message = _sharedlocalizer["PayPalPaymentUnconfirmed"]
            };
            var expected = await ExpectedPayPalPaymentAsync(payment, userId);
            if (expected == null) return failure;
            if (payment.Status == PaymentStatus.Paid) return new() { Data = MapVerifyResult(payment) };

            try
            {
                var receipt = await ReconcileOrCaptureAsync(payment, expected);
                if (string.IsNullOrWhiteSpace(receipt)) return failure;
                return await MarkPaidAsync(payment, receipt);
            }
            catch (PayPalDeclinedException)
            {
                await RecordDeclineAsync(payment.Id);
                failure.Message = _sharedlocalizer["PayPalPaymentDeclined"];
                return failure;
            }
            catch (Exception)
            {
                // An uncertain capture must remain available for reconciliation after a timeout.
                return failure;
            }
        }

        // Validate ownership and the order's current attempt before returning even a cached receipt.
        private async Task<OrderRow?> FindPayPalOrderAsync(PaymentRow payment, int? userId)
        {
            if (userId != payment.UserId || payment.Purpose != PaymentPurpose.Order ||
                payment.OrderId is not int orderId || payment.Amount <= 0) return null;

            var order = await _queryRepository.Table<OrderRow>().AsNoTracking()
                .SingleOrDefaultAsync(o => o.Id == orderId && o.UserId == userId && !o.Deleted);
            if (order == null || order.PaymentMethodId != PaymentMethod.Online || order.PaymentProviderId != PaymentProvider.PayPal || order.PaymentId != payment.Id ||
                order.FinalPrice - order.StoreCreditAmount != payment.Amount) return null;

            return order;
        }

        // Rebuild the original reference and currency from the owner's purchase, even after a gateway switch.
        private async Task<PayPalPayment?> ExpectedPayPalPaymentAsync(PaymentRow payment, int? userId)
        {
            if (payment.UserId != userId || payment.Amount <= 0) return null;
            var target = new PaymentTarget(payment.Purpose, payment.OrderId, payment.CreditTopUpId, payment.GiftCardPurchaseId);
            if (target.Reference is not { } reference) return null;
            var paid = payment.Status == PaymentStatus.Paid;
            CurrencyType? unit;
            switch (payment.Purpose)
            {
                case PaymentPurpose.Order:
                    var order = await FindPayPalOrderAsync(payment, userId);
                    if (order == null || (!paid && (order.OrderStatusId != OrderStatus.Pending ||
                        order.PaymentStatusId != PaymentStatus.Pending))) return null;
                    unit = order.UserCurrencyType;
                    break;
                case PaymentPurpose.CreditTopUp:
                    unit = await _queryRepository.Table<CreditTopUp>()
                        .Where(t => t.Id == payment.CreditTopUpId && t.UserId == userId && t.PaymentId == payment.Id &&
                            t.Amount == payment.Amount && (paid || t.PaymentStatusId == PaymentStatus.Pending))
                        .Select(t => (CurrencyType?)t.CurrencyType).SingleOrDefaultAsync();
                    break;
                case PaymentPurpose.GiftCardPurchase:
                    unit = await _queryRepository.Table<GiftCardPurchase>()
                        .Where(g => g.Id == payment.GiftCardPurchaseId && g.UserId == userId && g.PaymentId == payment.Id &&
                            g.Amount == payment.Amount && (paid || g.PaymentStatusId == PaymentStatus.Pending))
                        .Select(g => (CurrencyType?)g.CurrencyType).SingleOrDefaultAsync();
                    break;
                default:
                    return null;
            }

            var currency = unit switch
            {
                CurrencyType.Dollar => "USD",
                CurrencyType.Euro => "EUR",
                _ => null
            };
            return currency == null ? null :
                new PayPalPayment(payment.TransactionTrackingCode!, reference, payment.Amount, currency);
        }

        private async Task<string?> ReconcileOrCaptureAsync(PaymentRow payment, PayPalPayment expected)
        {
            // A prior capture may have completed even if Hydra never received the response.
            var receipt = await _paypal.GetCompletedCaptureAsync(expected);
            if (payment.Status == PaymentStatus.Pending && !await ClaimCaptureAsync(payment.Id)) return null;
            return receipt ?? await _paypal.CaptureOrderAsync(expected);
        }

        // Compete atomically with cancellation before sending a capture request.
        private async Task<bool> ClaimCaptureAsync(int paymentId)
        {
            var claimed = await _queryRepository.Table<PaymentRow>()
                .Where(p => p.Id == paymentId && !p.Deleted && p.Status == PaymentStatus.Pending)
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, PaymentStatus.CapturePending));
            return claimed == 1;
        }

        // A definitive decline allows a new attempt, but cannot downgrade a completed payment.
        private Task RecordDeclineAsync(int paymentId) =>
            _queryRepository.Table<PaymentRow>()
                .Where(p => p.Id == paymentId &&
                    (p.Status == PaymentStatus.CapturePending || p.Status == PaymentStatus.Pending))
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, PaymentStatus.Failed));

        // Record the receipt and settlement time together only after gateway verification.
        private async Task<Result<VerifyPaymentResultModel>> MarkPaidAsync(PaymentRow payment, string receipt)
        {
            payment.PaymentTrackingCode = receipt;
            payment.PaymentDateUtc = DateTime.UtcNow;
            payment.Status = PaymentStatus.Paid;
            await SavePaymentAsync(payment);
            return new() { Data = MapVerifyResult(payment) };
        }

        private async Task SavePaymentAsync(PaymentRow payment)
        {
            _commandRepository.Update(payment);
            await _commandRepository.SaveChangesAsync();
        }

        private static VerifyPaymentResultModel MapVerifyResult(PaymentRow payment) => new()
        {
            PaymentId = payment.Id,
            Purpose = payment.Purpose,
            OrderId = payment.OrderId,
            CreditTopUpId = payment.CreditTopUpId,
            GiftCardPurchaseId = payment.GiftCardPurchaseId,
            PaymentTrackingCode = payment.PaymentTrackingCode ?? string.Empty,
        };

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<Result<List<PaymentModel>>> GetMyPayments(int userId)
        {
            var result = new Result<List<PaymentModel>>();

            var list = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                .AsNoTracking()
                .Where(payment => payment.UserId == userId && !payment.Deleted)
                .OrderByDescending(x => x.Id)
                .Select(payment => new PaymentModel()
                {
                    Id = payment.Id,
                    UserId = payment.UserId,
                    Purpose = payment.Purpose,
                    OrderId = payment.OrderId,
                    CreditTopUpId = payment.CreditTopUpId,
                    GiftCardPurchaseId = payment.GiftCardPurchaseId,
                    TransactionTrackingCode = payment.TransactionTrackingCode,
                    PaymentTrackingCode = payment.PaymentTrackingCode,
                    PaymentDateUtc = payment.PaymentDateUtc,
                    PaymentMethodId = payment.PaymentMethodId,
                    PaymentProviderId = payment.PaymentProviderId,
                    Status = payment.Status,
                    Deleted = payment.Deleted,
                    CreatedOnUtc = payment.CreatedOnUtc,
                    CardType = payment.CardType,
                    CardName = payment.CardName,
                    MaskedCreditCardNumber = payment.MaskedCreditCardNumber,
                })
                .ToListAsync();

            result.Data = list;
            return result;
        }

        public async Task<Result<PaymentViewModel>> GetMyPaymentById(int userId, int paymentId)
        {
            var result = new Result<PaymentViewModel>();

            var payment = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                .AsNoTracking()
                .Where(p => p.Id == paymentId && p.UserId == userId && !p.Deleted)
                .Select(p => new PaymentViewModel()
                {
                    Id = p.Id,
                    TransactionTrackingCode = p.TransactionTrackingCode,
                    PaymentTrackingCode = p.PaymentTrackingCode,
                    PaymentDateUtc = p.PaymentDateUtc,
                    PaymentMethodId = p.PaymentMethodId,
                    PaymentProviderId = p.PaymentProviderId,
                    Status = p.Status,
                    CardName = p.CardName,
                    CardNumber = p.MaskedCreditCardNumber,
                })
                .FirstOrDefaultAsync();

            if (payment is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["PaymentNotFound"];
                return result;
            }

            result.Data = payment;
            return result;
        }


        /// <summary>
        ///
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<PaymentModel>>> GetList(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<PaymentModel>>();

            var list = await (from payment in _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                              where !payment.Deleted
                              select new PaymentModel()
                              {
                                  Id = payment.Id,
                                  UserId = payment.UserId,
                                  Purpose = payment.Purpose,
                                  OrderId = payment.OrderId,
                                  CreditTopUpId = payment.CreditTopUpId,
                                  GiftCardPurchaseId = payment.GiftCardPurchaseId,
                                  TransactionTrackingCode = payment.TransactionTrackingCode,
                                  PaymentTrackingCode = payment.PaymentTrackingCode,
                                  PaymentDateUtc = payment.PaymentDateUtc,
                                  PaymentMethodId = payment.PaymentMethodId,
                                  PaymentProviderId = payment.PaymentProviderId,
                                  Status = payment.Status,
                                  Deleted = payment.Deleted,
                                  CreatedOnUtc = payment.CreatedOnUtc,
                                  CardType = payment.CardType,
                                  CardName = payment.CardName,
                                  CardNumber = payment.CardNumber,
                                  MaskedCreditCardNumber = payment.MaskedCreditCardNumber,
                                  CardCvv2 = payment.CardCvv2,
                                  CardExpirationMonth = payment.CardExpirationMonth,
                                  CardExpirationYear = payment.CardExpirationYear,

                              }).OrderByDescending(x => x.Id).ToPaginatedListAsync(dataGrid);

            result.Data = list;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<PaymentModel>> GetById(int id)
        {
            var result = new Result<PaymentModel>();
            var payment = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>().FirstOrDefaultAsync(x => x.Id == id);

            var paymentModel = new PaymentModel()
            {
                Id = payment.Id,
                UserId = payment.UserId,
                Purpose = payment.Purpose,
                OrderId = payment.OrderId,
                CreditTopUpId = payment.CreditTopUpId,
                GiftCardPurchaseId = payment.GiftCardPurchaseId,
                TransactionTrackingCode = payment.TransactionTrackingCode,
                PaymentTrackingCode = payment.PaymentTrackingCode,
                PaymentDateUtc = payment.PaymentDateUtc,
                PaymentMethodId = payment.PaymentMethodId,
                PaymentProviderId = payment.PaymentProviderId,
                Status = payment.Status,
                Deleted = payment.Deleted,
                CreatedOnUtc = payment.CreatedOnUtc,
                CardType = payment.CardType,
                CardName = payment.CardName,
                CardNumber = payment.CardNumber,
                MaskedCreditCardNumber = payment.MaskedCreditCardNumber,
                CardCvv2 = payment.CardCvv2,
                CardExpirationMonth = payment.CardExpirationMonth,
                CardExpirationYear = payment.CardExpirationYear,

            };
            result.Data = paymentModel;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<PaymentViewModel>> GetOrderPaymentById(int id)
        {
            var result = new Result<PaymentViewModel>();
            // an order may have several attempts: prefer the successful one, otherwise the latest
            var payment = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                .Where(x => x.OrderId == id)
                .OrderByDescending(x => x.Status == PaymentStatus.Paid)
                .ThenByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            if (payment is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["PaymentNotFound"];
                return result;
            }

            var paymentModel = new PaymentViewModel
            {
                Id = payment.Id,
                TransactionTrackingCode = payment.TransactionTrackingCode,
                PaymentTrackingCode = payment.PaymentTrackingCode,
                PaymentDateUtc = payment.PaymentDateUtc,
                PaymentMethodId = payment.PaymentMethodId,
                PaymentProviderId = payment.PaymentProviderId,
                Status = payment.Status,
                CardName = payment.CardName,
                CardNumber = payment.CardNumber
            };
            result.Data = paymentModel;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="paymentModel"></param>
        /// <returns></returns>
        public async Task<Result<PaymentModel>> Add(PaymentModel paymentModel)
        {
            var result = new Result<PaymentModel>();
            try
            {
                bool isExist = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>().AnyAsync(x => x.Id == paymentModel.Id);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["IdAlreadyExists"];
                    result.Errors.Add(new Error(nameof(paymentModel.Id), _sharedlocalizer["IdAlreadyExists"]));
                    return result;
                }
                var payment = new Ecommerce.Core.Domain.Payment()
                {
                    UserId = paymentModel.UserId,
                    Purpose = paymentModel.Purpose,
                    OrderId = paymentModel.OrderId,
                    CreditTopUpId = paymentModel.CreditTopUpId,
                    GiftCardPurchaseId = paymentModel.GiftCardPurchaseId,
                    TransactionTrackingCode = paymentModel.TransactionTrackingCode,
                    PaymentTrackingCode = paymentModel.PaymentTrackingCode,
                    PaymentDateUtc = paymentModel.PaymentDateUtc,
                    PaymentMethodId = paymentModel.PaymentMethodId,
                    PaymentProviderId = paymentModel.PaymentProviderId,
                    Status = paymentModel.Status,
                    Deleted = paymentModel.Deleted,
                    CreatedOnUtc = paymentModel.CreatedOnUtc,
                    CardType = paymentModel.CardType,
                    CardName = paymentModel.CardName,
                    CardNumber = paymentModel.CardNumber,
                    MaskedCreditCardNumber = paymentModel.MaskedCreditCardNumber,
                    CardCvv2 = paymentModel.CardCvv2,
                    CardExpirationMonth = paymentModel.CardExpirationMonth,
                    CardExpirationYear = paymentModel.CardExpirationYear,

                };

                await _commandRepository.InsertAsync(payment);
                await _commandRepository.SaveChangesAsync();

                paymentModel.Id = payment.Id;

                result.Data = paymentModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="paymentModel"></param>
        /// <returns></returns>
        public async Task<Result<PaymentModel>> Update(PaymentModel paymentModel)
        {
            var result = new Result<PaymentModel>();
            try
            {
                var payment = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>().FirstAsync(x => x.Id == paymentModel.Id);
                if (payment is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["PaymentNotFound"];
                    return result;
                }
                bool isExist = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>().AnyAsync(x => x.Id != paymentModel.Id);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["IdAlreadyExists"];
                    result.Errors.Add(new Error(nameof(paymentModel.Id), _sharedlocalizer["IdAlreadyExists"]));
                    return result;
                }
                payment.UserId = paymentModel.UserId;
                payment.Purpose = paymentModel.Purpose;
                payment.OrderId = paymentModel.OrderId;
                payment.CreditTopUpId = paymentModel.CreditTopUpId;
                payment.GiftCardPurchaseId = paymentModel.GiftCardPurchaseId;
                payment.TransactionTrackingCode = paymentModel.TransactionTrackingCode;
                payment.PaymentTrackingCode = paymentModel.PaymentTrackingCode;
                payment.PaymentDateUtc = paymentModel.PaymentDateUtc;
                // The original method and provider are immutable after the attempt is created.
                payment.Status = paymentModel.Status;
                payment.Deleted = paymentModel.Deleted;
                payment.CreatedOnUtc = paymentModel.CreatedOnUtc;
                payment.CardType = paymentModel.CardType;
                payment.CardName = paymentModel.CardName;
                payment.CardNumber = paymentModel.CardNumber;
                payment.MaskedCreditCardNumber = paymentModel.MaskedCreditCardNumber;
                payment.CardCvv2 = paymentModel.CardCvv2;
                payment.CardExpirationMonth = paymentModel.CardExpirationMonth;
                payment.CardExpirationYear = paymentModel.CardExpirationYear;

                _commandRepository.Update(payment);
                await _commandRepository.SaveChangesAsync();

                result.Data = paymentModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result> Delete(int id)
        {
            var result = new Result();
            var payment = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>().FirstOrDefaultAsync(x => x.Id == id);
            if (payment is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["PaymentNotFound"];
                return result;
            }

            _commandRepository.Delete(payment);
            await _commandRepository.SaveChangesAsync();

            return result;
        }

    }
}