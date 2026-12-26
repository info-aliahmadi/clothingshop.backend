using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel;
using Hydra.Kernel.Extension;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Order.Api.Services;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Interfaces.Zarinpal;
using Hydra.Order.Core.Models;
using Hydra.Order.Core.Models.Paypal;
using Microsoft.EntityFrameworkCore;
using System.Linq.Dynamic.Core;
using System.Transactions;


using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Payment.Api.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IZarinpalClientService _zarinpalClientService;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;
        public PaymentService(IQueryRepository queryRepository, ICommandRepository commandRepository, IZarinpalClientService zarinpalClientService, IStringLocalizer<SharedResource> sharedlocalizer)
        {
            _sharedlocalizer = sharedlocalizer;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _zarinpalClientService = zarinpalClientService;
        }

        // --- User-facing methods ---

        /// <summary>
        ///
        /// </summary>
        /// <param name="paymentModel"></param>
        /// <returns></returns>
        public async Task<Result<PreparePaymentModel>> PreparePaymentAsync(
            int userId,
            decimal amount,
            string? userMobile,
            string? userEmail,
            PaymentMethod paymentMethod,
            PaymentPurpose purpose,
            int? orderId = null,
            int? creditTopUpId = null,
            int? giftCardPurchaseId = null)
        {
            var result = new Result<PreparePaymentModel>();
            try
            {
                if (amount <= 0)
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["AmountNotValid"];
                    result.Errors.Add(new Error(nameof(amount), _sharedlocalizer["AmountNotValid"]));
                    return result;
                }
                if (paymentMethod != PaymentMethod.CreditCard)
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["PaymentCreditCardOnly"];
                    result.Errors.Add(new Error(nameof(paymentMethod), _sharedlocalizer["PaymentCreditCardOnly"]));
                    return result;
                }

                var metadataOrderId = ResolveZarinpalMetadataId(purpose, orderId, creditTopUpId, giftCardPurchaseId);
                if (metadataOrderId is null)
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["AmountNotValid"];
                    result.Errors.Add(new Error(nameof(purpose), "Related entity id is required for payment purpose."));
                    return result;
                }

                // convert to toman
                var parsedAmount = (int)amount;

                Console.WriteLine("[zarinpal] : Started");

                var zarinpalCreatePayment = await _zarinpalClientService.CreatePaymentAsync(
                    metadataOrderId,
                    parsedAmount,
                    userMobile,
                    userEmail);

                Console.WriteLine("[zarinpal] : zarinpalCreatePayment.Errors:" + zarinpalCreatePayment.Errors);
                Console.WriteLine("[zarinpal] : zarinpalCreatePayment.Message:" + zarinpalCreatePayment.Message);
                Console.WriteLine("[zarinpal] : zarinpalCreatePayment.Succeeded:" + zarinpalCreatePayment.Succeeded);

                if (!zarinpalCreatePayment.Succeeded)
                {
                    result.Errors = zarinpalCreatePayment.Errors;
                    result.Message = zarinpalCreatePayment.Message;
                    result.Status = zarinpalCreatePayment.Status;
                    return result;
                }
                var dateTime = DateTime.UtcNow;
                // Authority
                var transactionCode = zarinpalCreatePayment.Data.data.authority;

                Console.WriteLine("[transactionCode] : " + transactionCode);

                var payment = new Ecommerce.Core.Domain.Payment()
                {
                    UserId = userId,
                    Purpose = purpose,
                    OrderId = purpose == PaymentPurpose.Order ? orderId : null,
                    CreditTopUpId = purpose == PaymentPurpose.CreditTopUp ? creditTopUpId : null,
                    GiftCardPurchaseId = purpose == PaymentPurpose.GiftCardPurchase ? giftCardPurchaseId : null,
                    Amount = amount,
                    TransactionTrackingCode = transactionCode,
                    PaymentTrackingCode = string.Empty,
                    PaymentDateUtc = dateTime,
                    PaymentTypeId = paymentMethod,
                    Status = PaymentStatus.Pending,
                    Deleted = false,
                    CreatedOnUtc = dateTime,
                    CardType = string.Empty,
                    CardName = string.Empty,
                    CardNumber = string.Empty,
                    MaskedCreditCardNumber = string.Empty,
                    CardCvv2 = string.Empty,
                    CardExpirationMonth = string.Empty,
                    CardExpirationYear = string.Empty,
                };

                await _commandRepository.InsertAsync(payment);
                await _commandRepository.SaveChangesAsync();

                Console.WriteLine("[Payment] : SaveChangesAsync");

                result.Data = new PreparePaymentModel()
                {
                    Purpose = purpose,
                    OrderId = orderId ?? 0,
                    CreditTopUpId = creditTopUpId,
                    GiftCardPurchaseId = giftCardPurchaseId,
                    PaymentId = payment.Id,
                    TransactionTrackingCode = transactionCode,
                    RedirectUrl = zarinpalCreatePayment.Data.RedirectUrl
                };

                return result;
            }
            catch (Exception e)
            {

                Console.WriteLine("[Exception] : " + e.Message);
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        private static string? ResolveZarinpalMetadataId(
            PaymentPurpose purpose,
            int? orderId,
            int? creditTopUpId,
            int? giftCardPurchaseId) =>
            purpose switch
            {
                PaymentPurpose.Order when orderId is int oid && oid > 0 => oid.ToString(),
                PaymentPurpose.CreditTopUp when creditTopUpId is int tid && tid > 0 => $"credit-topup-{tid}",
                PaymentPurpose.GiftCardPurchase when giftCardPurchaseId is int gid && gid > 0 => $"gift-card-{gid}",
                _ => null,
            };

        /// <summary>
        /// 
        /// </summary>
        /// <param name="transactionTrackingCode">Authority</param>
        /// <param name="status"></param>
        /// <returns></returns>
        public async Task<Result<VerifyPaymentResultModel>> VerifyPayment(
            ConfirmOrderRequest confirmOrderRequest,
            PaymentPurpose expectedPurpose = PaymentPurpose.Order)
        {
            Console.WriteLine("[zarinpal VerifyPayment] : Started");
            var result = new Result<VerifyPaymentResultModel>();
            try
            {
                var payment = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    .FirstOrDefaultAsync(x =>
                        x.TransactionTrackingCode == confirmOrderRequest.Authority &&
                        !x.Deleted);

                if (payment is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["PaymentNotFound"];
                    Console.WriteLine("[Payment not found]");
                    return result;
                }

                if (payment.Purpose != expectedPurpose)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["PaymentNotFound"];
                    Console.WriteLine($"[Payment purpose mismatch] expected={expectedPurpose} actual={payment.Purpose}");
                    return result;
                }

                result.Data = MapVerifyResult(payment);

                // Idempotent: already paid
                if (payment.Status == PaymentStatus.Paid)
                {
                    return result;
                }

                Console.WriteLine($"[payment.Amount, confirmOrderRequest.Authority]" + (int)payment.Amount + "----" + confirmOrderRequest.Authority);

                // becarefull the verify based on IRR
                var verifyPaymentRequest = await _zarinpalClientService.VerifyPaymentAsync((int)(payment.Amount), confirmOrderRequest.Authority);

                Console.WriteLine($"[verifyPaymentRequest.Succeeded]" + verifyPaymentRequest.Succeeded);
                Console.WriteLine($"[verifyPaymentRequest.Status]" + verifyPaymentRequest.Status);
                Console.WriteLine($"[verifyPaymentRequest.Message]" + verifyPaymentRequest.Message);
                Console.WriteLine($"[verifyPaymentRequest.StatusDescription]" + verifyPaymentRequest.StatusDescription);


                if (verifyPaymentRequest.Succeeded == false)
                {
                    payment.Status = PaymentStatus.Failed;

                    _commandRepository.Update(payment);
                    await _commandRepository.SaveChangesAsync();

                    result.Errors = verifyPaymentRequest.Errors;
                    result.Message = verifyPaymentRequest.Message;
                    result.Status = verifyPaymentRequest.Status;
                    return result;
                }


                Console.WriteLine($"[verifyPaymentRequest.Data.data.ref_id]" + verifyPaymentRequest.Data.data.ref_id);
                Console.WriteLine($"[verifyPaymentRequest.Data.data.card_hash]" + verifyPaymentRequest.Data.data.card_hash);
                Console.WriteLine($"[verifyPaymentRequest.Data.data.card_pan]" + verifyPaymentRequest.Data.data.card_pan);

                payment.PaymentTrackingCode = verifyPaymentRequest.Data.data.ref_id.ToString();
                payment.CardNumber = verifyPaymentRequest.Data.data.card_hash ?? string.Empty;
                payment.MaskedCreditCardNumber = verifyPaymentRequest.Data.data.card_pan ?? string.Empty;
                payment.PaymentDateUtc = DateTime.UtcNow;
                payment.Status = PaymentStatus.Paid;

                _commandRepository.Update(payment);
                await _commandRepository.SaveChangesAsync();

                result.Data = MapVerifyResult(payment);
                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        private static VerifyPaymentResultModel MapVerifyResult(Ecommerce.Core.Domain.Payment payment) => new()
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
                    PaymentTypeId = payment.PaymentTypeId,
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
                    PaymentTypeId = p.PaymentTypeId,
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
                                  PaymentTypeId = payment.PaymentTypeId,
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
                PaymentTypeId = payment.PaymentTypeId,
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
                PaymentTypeId = payment.PaymentTypeId,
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
                    PaymentTypeId = paymentModel.PaymentTypeId,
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
                payment.PaymentTypeId = paymentModel.PaymentTypeId;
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