using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Kernel.Setting.Interface;
using Hydra.Order.Core.Interfaces.Shipping;
using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Kernel;
using Hydra.Kernel.Enums;
using Hydra.Kernel.Extension;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Resources;
using Hydra.Order.Api.Service.Invoice;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;

namespace Hydra.Order.Api.Services
{
    public class OrderService : IOrderService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;
        private readonly IPaymentService _paymentService;
        private readonly IShippingCalculator _shipping;
        private readonly CheckoutGateway _gateway;
        private readonly ICreditService _creditService;
        private readonly IAdminNotificationService _adminNotificationService;
        private readonly ICustomerNotificationService _customerNotificationService;
        private readonly IHostEnvironment _hostEnvironment;

        private readonly IShopSettingService _shop;
        private readonly IOrderPolicySettingService _orderPolicy;

        public OrderService(
            IShopSettingService shop,
            IOrderPolicySettingService orderPolicy,
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IPaymentService paymentService,
            CheckoutGateway gateway,
            IShippingCalculator shipping,
            ICreditService creditService,
            IAdminNotificationService adminNotificationService,
            ICustomerNotificationService customerNotificationService,
            IStringLocalizer<SharedResource> sharedlocalizer,
            IHostEnvironment hostEnvironment)
        {
            _shop = shop;
            _orderPolicy = orderPolicy;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _paymentService = paymentService;
            _gateway = gateway;
            _shipping = shipping;
            _creditService = creditService;
            _adminNotificationService = adminNotificationService;
            _customerNotificationService = customerNotificationService;
            _sharedlocalizer = sharedlocalizer;
            _hostEnvironment = hostEnvironment;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<OrderModel>>> GetList(GridDataBound dataGrid)
        {
            return await GetListByDeleted(dataGrid, deleted: false);
        }

        public async Task<Result<PaginatedList<OrderModel>>> GetTrashList(GridDataBound dataGrid)
        {
            return await GetListByDeleted(dataGrid, deleted: true);
        }

        private async Task<Result<PaginatedList<OrderModel>>> GetListByDeleted(GridDataBound dataGrid, bool deleted)
        {
            var result = new Result<PaginatedList<OrderModel>>();

            var list = await (from order in _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                    .Include(x => x.User)
                    .Include(x => x.OrderNotes)
                    .Where(x => x.Deleted == deleted)
                              join payment in _queryRepository.Table<Ecommerce.Core.Domain.Payment>() on order.PaymentId equals (int?)payment.Id
                              into pays
                              from pay in pays.DefaultIfEmpty()

                              join shipment in _queryRepository.Table<Shipment>() on order.Id equals shipment.OrderId
                              into ships
                              from ship in ships.DefaultIfEmpty()

                              select new OrderModel()
                              {
                                  Id = order.Id,
                                  UserId = order.UserId,
                                  UserName = order.User.Name,
                                  UserEmail = order.User.Email,
                                  UserAvatar = order.User.Avatar,
                                  ShipmentId = order.ShipmentId,
                                  AddressId = order.AddressId,
                                  Address = new OrderAddressModel
                                  {
                                      CountryName = order.Address.Country.Name,
                                      StateProvinceName = order.Address.StateProvince.Name,
                                      City = order.Address.City,
                                      Address1 = order.Address.Address1,
                                      ZipPostalCode = order.Address.ZipPostalCode,
                                      PhoneNumber = order.Address.PhoneNumber
                                  },
                                  AddressSnapshot = order.AddressSnapshot,
                                  DeliveryNote = order.OrderNotes
                                      .Where(n => n.DisplayToCustomer)
                                      .OrderBy(n => n.CreatedOnUtc)
                                      .Select(n => n.Note)
                                      .FirstOrDefault(),
                                  RecipientName = order.RecipientName,
                                  RecipientEmail = order.RecipientEmail,
                                  RecipientPhone = order.RecipientPhone,
                                  ShippingMethodId = order.ShippingMethodId,
                                  PayShippingNow = order.PayShippingNow,
                                  OrderStatusId = order.OrderStatusId,
                                  ShippingStatusId = order.ShippingStatusId,
                                  PaymentStatusId = order.PaymentStatusId,
                                  PaymentMethodId = order.PaymentMethodId,
                                  PaymentProviderId = order.PaymentProviderId,
                                  UserCurrencyType = order.UserCurrencyType,
                                  ShippingTax = order.ShippingTax,
                                  ShippingAmount = order.ShippingAmount,
                                  ShippingAmountTax = order.ShippingAmountTax,
                                  TaxAmount = order.TaxAmount,
                                  DiscountAmount = order.DiscountAmount,
                                  TotalAmount = order.TotalAmount,
                                  FinalPrice = order.FinalPrice,
                                  StoreCreditAmount = order.StoreCreditAmount,
                                  GiftWrap = order.GiftWrap,
                                  GiftWrapAmount = order.GiftWrapAmount,
                                  RefundedAmount = order.RefundedAmount,
                                  CustomerIp = order.CustomerIp,
                                  AllowStoringCreditCardNumber = order.AllowStoringCreditCardNumber,
                                  PaymentDateUtc = pay.PaymentDateUtc,
                                  Deleted = order.Deleted,
                                  CreatedOnUtc = order.CreatedOnUtc,
                                  TransactionTrackingCode = pay.TransactionTrackingCode,
                                  PaymentTrackingCode = pay.PaymentTrackingCode,
                                  TrackingNumber = ship.TrackingNumber,
                                  // Prefer customer-visible notes first (used e.g. as shipment customerNote).
                                  OrderNotes = order.OrderNotes
                                      .OrderByDescending(x => x.DisplayToCustomer)
                                      .ThenBy(x => x.CreatedOnUtc)
                                      .Select(x => x.Note)
                                      .ToList()

                              }).OrderByDescending(x => x.Id)
                              .ToPaginatedListAsync(dataGrid, new[] { "UserName", "UserEmail", "TransactionTrackingCode", "PaymentTrackingCode", "TrackingNumber", "AddressSnapshot" });

            result.Data = list;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<OrderModel>> GetById(int id)
        {
            var result = new Result<OrderModel>();
            var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                .Include(x => x.User)
                .Include(x => x.OrderNotes)
                .Include(x => x.Address).ThenInclude(a => a.Country)
                .Include(x => x.Address).ThenInclude(a => a.StateProvince)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (order is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["OrderNotFound"];
                return result;
            }

            var payment = order.PaymentId.HasValue
                ? await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    .FirstOrDefaultAsync(x => x.Id == order.PaymentId.Value)
                : null;

            var shipment = await _queryRepository.Table<Shipment>()
                .FirstOrDefaultAsync(x => x.OrderId == order.Id);

            var orderModel = new OrderModel()
            {
                Id = order.Id,
                UserId = order.UserId,
                UserName = order.User?.Name,
                UserEmail = order.User?.Email,
                UserAvatar = order.User?.Avatar,
                ShipmentId = order.ShipmentId,
                AddressId = order.AddressId,
                Address = MapAddress(order.Address),
                AddressSnapshot = order.AddressSnapshot,
                DeliveryNote = order.OrderNotes?
                    .Where(n => n.DisplayToCustomer)
                    .OrderBy(n => n.CreatedOnUtc)
                    .Select(n => n.Note)
                    .FirstOrDefault(),
                RecipientName = order.RecipientName,
                RecipientEmail = order.RecipientEmail,
                RecipientPhone = order.RecipientPhone,
                ShippingMethodId = order.ShippingMethodId,
                PayShippingNow = order.PayShippingNow,
                OrderStatusId = order.OrderStatusId,
                ShippingStatusId = order.ShippingStatusId,
                PaymentStatusId = order.PaymentStatusId,
                PaymentMethodId = order.PaymentMethodId,
                PaymentProviderId = order.PaymentProviderId,
                UserCurrencyType = order.UserCurrencyType,
                ShippingTax = order.ShippingTax,
                ShippingAmount = order.ShippingAmount,
                ShippingAmountTax = order.ShippingAmountTax,
                TaxAmount = order.TaxAmount,
                DiscountAmount = order.DiscountAmount,
                TotalAmount = order.TotalAmount,
                FinalPrice = order.FinalPrice,
                StoreCreditAmount = order.StoreCreditAmount,
                GiftWrap = order.GiftWrap,
                GiftWrapAmount = order.GiftWrapAmount,
                RefundedAmount = order.RefundedAmount,
                CustomerIp = order.CustomerIp,
                AllowStoringCreditCardNumber = order.AllowStoringCreditCardNumber,
                PaymentDateUtc = payment?.PaymentDateUtc,
                TransactionTrackingCode = payment?.TransactionTrackingCode,
                PaymentTrackingCode = payment?.PaymentTrackingCode,
                TrackingNumber = shipment?.TrackingNumber,
                // Prefer customer-visible notes first (used e.g. as shipment customerNote).
                OrderNotes = order.OrderNotes?
                    .OrderByDescending(x => x.DisplayToCustomer)
                    .ThenBy(x => x.CreatedOnUtc)
                    .Select(x => x.Note)
                    .ToList() ?? new List<string>(),
                Deleted = order.Deleted,
                CreatedOnUtc = order.CreatedOnUtc
            };
            result.Data = orderModel;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="orderModel"></param>
        /// <returns></returns>
        public async Task<Result<OrderModel>> Update(OrderModel orderModel)
        {
            var result = new Result<OrderModel>();
            try
            {
                var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>().FirstOrDefaultAsync(x => x.Id == orderModel.Id);
                if (order is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }
                bool isExist = await _queryRepository.Table<Ecommerce.Core.Domain.Order>().AnyAsync(x => x.Id != orderModel.Id);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["IdAlreadyExists"];
                    result.Errors.Add(new Error(nameof(orderModel.Id), _sharedlocalizer["IdAlreadyExists"]));
                    return result;
                }
                order.UserId = orderModel.UserId;
                order.ShipmentId = orderModel.ShipmentId;
                order.AddressId = orderModel.AddressId;
                order.ShippingMethodId = orderModel.ShippingMethodId;
                order.OrderStatusId = (OrderStatus)orderModel.OrderStatusId;
                order.ShippingStatusId = (ShippingStatus)orderModel.ShippingStatusId;
                order.PaymentStatusId = orderModel.PaymentStatusId;
                // Editing an order or its status must preserve its original payment route.
                order.UserCurrencyType = orderModel.UserCurrencyType;
                order.ShippingTax = order.ShippingTax;
                order.ShippingAmount = order.ShippingAmount;
                order.ShippingAmountTax = order.ShippingAmountTax;
                order.TaxAmount = order.TaxAmount;
                order.DiscountAmount = order.DiscountAmount;
                order.TotalAmount = order.TotalAmount;
                order.FinalPrice = order.FinalPrice;
                order.RefundedAmount = orderModel.RefundedAmount;
                order.CustomerIp = orderModel.CustomerIp;
                order.AllowStoringCreditCardNumber = orderModel.AllowStoringCreditCardNumber;

                order.Deleted = orderModel.Deleted;
                order.CreatedOnUtc = orderModel.CreatedOnUtc;

                _commandRepository.Update(order);
                await _commandRepository.SaveChangesAsync();

                result.Data = orderModel;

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
        /// 
        /// </summary>
        /// <param name="orderModel"></param>
        /// <returns></returns>
        public async Task<Result<OrderChangeStatusModel>> UpdateState(OrderChangeStatusModel orderStatusModel)
        {
            var result = new Result<OrderChangeStatusModel>();
            try
            {
                var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>().FirstOrDefaultAsync(x => x.Id == orderStatusModel.OrderId);
                if (order is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }

                if (order.Deleted)
                {
                    result.Status = ResultStatusEnum.IsNotAllowed;
                    result.Message = _sharedlocalizer["OrderCannotUpdateDeleted"];
                    return result;
                }

                var validationError = ValidateOrderStateTransition(order, orderStatusModel);
                if (validationError != null)
                {
                    result.Status = ResultStatusEnum.IsNotAllowed;
                    result.Message = validationError;
                    return result;
                }

                var shippingTimingLocked = order.PaymentStatusId is PaymentStatus.Paid
                    or PaymentStatus.PartiallyRefunded
                    or PaymentStatus.Refunded;
                var shippingTimingChanged = !shippingTimingLocked
                    && order.ShippingAmount > 0
                    && order.PayShippingNow != orderStatusModel.PayShippingNow;
                if (shippingTimingChanged)
                {
                    order.FinalPrice += orderStatusModel.PayShippingNow
                        ? order.ShippingAmount
                        : -order.ShippingAmount;
                }

                order.ShippingMethodId = orderStatusModel.ShippingMethodId;
                order.ShippingStatusId = orderStatusModel.ShippingStatusId;
                order.OrderStatusId = orderStatusModel.OrderStatusId;
                order.PaymentStatusId = orderStatusModel.PaymentStatusId;
                // Editing an order or its status must preserve its original payment route.
                if (!shippingTimingLocked)
                    order.PayShippingNow = orderStatusModel.PayShippingNow;

                // Keep the linked payment record in sync when payment status changes.
                if (order.PaymentId.HasValue)
                {
                    var payment = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                        .FirstOrDefaultAsync(x => x.Id == order.PaymentId.Value && !x.Deleted);
                    if (payment != null)
                    {
                        if (shippingTimingChanged && payment.Status == PaymentStatus.Pending)
                            payment.Amount = order.FinalPrice;
                        if (payment.Status != orderStatusModel.PaymentStatusId)
                            payment.Status = orderStatusModel.PaymentStatusId;
                        _commandRepository.Update(payment);
                    }
                }

                _commandRepository.Update(order);
                await _commandRepository.SaveChangesAsync();

                orderStatusModel.PayShippingNow = order.PayShippingNow;
                result.Data = orderStatusModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        private static string? ValidateOrderStateTransition(Ecommerce.Core.Domain.Order order, OrderChangeStatusModel next)
        {
            if (order.OrderStatusId == OrderStatus.Cancelled && next.OrderStatusId != OrderStatus.Cancelled)
            {
                return "Cancelled orders cannot be reopened. Restore workflow by creating a new order if needed.";
            }

            if (next.OrderStatusId == OrderStatus.Complete &&
                next.PaymentStatusId != PaymentStatus.Paid &&
                next.PaymentStatusId != PaymentStatus.Authorized)
            {
                return "Order can only be marked Complete when payment is Paid or Authorized.";
            }

            if (next.OrderStatusId == OrderStatus.Cancelled &&
                (next.PaymentStatusId == PaymentStatus.Paid || next.PaymentStatusId == PaymentStatus.Authorized))
            {
                return "Cannot cancel a paid order from status form. Use refund flow or mark payment as Refunded first.";
            }

            if ((next.ShippingStatusId == ShippingStatus.Shipped || next.ShippingStatusId == ShippingStatus.Delivered) &&
                next.OrderStatusId == OrderStatus.Cancelled)
            {
                return "Cancelled orders cannot be marked as shipped or delivered.";
            }

            return null;
        }

        /// <summary>
        /// Soft-deletes an order.
        /// </summary>
        public async Task<Result> Delete(int id)
        {
            var result = new Result();
            var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>().FirstOrDefaultAsync(x => x.Id == id);
            if (order is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["OrderNotFound"];
                return result;
            }

            order.Deleted = true;
            _commandRepository.Update(order);
            await _commandRepository.SaveChangesAsync();

            return result;
        }

        public async Task<Result> Restore(int id)
        {
            var result = new Result();
            var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>().FirstOrDefaultAsync(x => x.Id == id);
            if (order is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["OrderNotFound"];
                return result;
            }

            order.Deleted = false;
            _commandRepository.Update(order);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result> Remove(int id)
        {
            var result = new Result();
            try
            {
                var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>().FirstOrDefaultAsync(x => x.Id == id);
                if (order is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }

                _commandRepository.Delete(order);
                await _commandRepository.SaveChangesAsync();
                return result;
            }
            catch (DbUpdateException e)
            {
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = _sharedlocalizer["OrderCannotDeleteReferenced"];
                result.Errors.Add(new Error(nameof(Remove), e.InnerException?.Message ?? e.Message));
                return result;
            }
            catch (Exception e)
            {
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = e.Message;
                return result;
            }
        }

        public async Task<Result> CancelOrderByAdmin(int orderId)
        {
            var result = new Result();
            try
            {
                var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                    .Include(x => x.OrderItems)
                    .FirstOrDefaultAsync(x => x.Id == orderId && !x.Deleted);

                if (order is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }

                if (order.OrderStatusId == OrderStatus.Cancelled)
                {
                    return result;
                }

                if (order.OrderStatusId != OrderStatus.Pending)
                {
                    result.Status = ResultStatusEnum.Failed;
                    result.Message = _sharedlocalizer["OnlyPendingOrdersCanCancelByAdmin"];
                    return result;
                }

                if (order.PaymentStatusId == PaymentStatus.Paid || order.PaymentStatusId == PaymentStatus.Authorized)
                {
                    result.Status = ResultStatusEnum.IsNotAllowed;
                    result.Message = _sharedlocalizer["CannotCancelPaidOrder"];
                    return result;
                }

                await CancelPendingOrderInternalAsync(order);
                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        public async Task<Result<List<OrderNoteModel>>> GetOrderNotes(int orderId)
        {
            var result = new Result<List<OrderNoteModel>>();
            var notes = await _queryRepository.Table<OrderNote>()
                .Where(x => x.OrderId == orderId)
                .OrderByDescending(x => x.CreatedOnUtc)
                .Select(x => new OrderNoteModel
                {
                    Id = x.Id,
                    Note = x.Note,
                    UserId = x.UserId,
                    OrderId = x.OrderId,
                    IsRead = x.IsRead,
                    DisplayToCustomer = x.DisplayToCustomer,
                    CreatedOnUtc = x.CreatedOnUtc
                })
                .ToListAsync();
            result.Data = notes;
            return result;
        }

        public async Task<Result<OrderNoteModel>> AddOrderNote(int userId, OrderNoteModel noteModel)
        {
            var result = new Result<OrderNoteModel>();
            try
            {
                var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                    .Include(x => x.User)
                    .FirstOrDefaultAsync(x => x.Id == noteModel.OrderId && !x.Deleted);
                if (order is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }

                if (string.IsNullOrWhiteSpace(noteModel.Note))
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["NoteRequired"];
                    return result;
                }

                var entity = new OrderNote
                {
                    Note = noteModel.Note.Trim(),
                    UserId = userId,
                    OrderId = noteModel.OrderId,
                    IsRead = false,
                    DisplayToCustomer = noteModel.DisplayToCustomer,
                    CreatedOnUtc = DateTime.UtcNow
                };
                await _commandRepository.InsertAsync(entity);
                await _commandRepository.SaveChangesAsync();

                noteModel.Id = entity.Id;
                noteModel.UserId = userId;
                noteModel.DisplayToCustomer = entity.DisplayToCustomer;
                noteModel.CreatedOnUtc = entity.CreatedOnUtc;
                result.Data = noteModel;

                if (entity.DisplayToCustomer)
                {
                    var toEmail = !string.IsNullOrWhiteSpace(order.User?.Email)
                        ? order.User!.Email
                        : order.RecipientEmail;
                    var toPhone = !string.IsNullOrWhiteSpace(order.User?.PhoneNumber)
                        ? order.User!.PhoneNumber
                        : order.RecipientPhone;
                    var customerName = !string.IsNullOrWhiteSpace(order.User?.Name)
                        ? order.User!.Name
                        : order.RecipientName;

                    await _customerNotificationService.NotifyAsync(CustomerNotificationEvent.OrderNote, new CustomerNotificationPayload
                    {
                        ToEmail = toEmail,
                        ToPhone = toPhone,
                        CustomerName = customerName,
                        UserId = order.UserId,
                        RelatedEntityType = "Order",
                        RelatedEntityId = order.Id,
                        OrderId = order.Id,
                        Note = entity.Note,
                    });
                }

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
        /// <param name="userId"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<OrderModel>>> GetMyOrders(
            int userId,
            int pageIndex = 1,
            int pageSize = 10)
        {
            var result = new Result<PaginatedList<OrderModel>>();
            pageIndex = Math.Max(1, pageIndex);
            pageSize = Math.Clamp(pageSize, 1, 50);

            var ordersBase = _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                .Where(x => x.UserId == userId);

            var totalItems = await ordersBase.LongCountAsync();

            var orderIds = await ordersBase
                .OrderByDescending(x => x.Id)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .Select(x => x.Id)
                .ToListAsync();

            if (orderIds.Count == 0)
            {
                result.Data = new PaginatedList<OrderModel>(
                    new List<OrderModel>(),
                    totalItems,
                    pageIndex,
                    pageSize);
                return result;
            }

            var list = await (from order in _queryRepository.Table<Ecommerce.Core.Domain.Order>().Include(x => x.OrderItems)
                                  .ThenInclude(x => x.ProductVariant).ThenInclude(x => x.Product)
                                  .Include(x => x.User)
                                  .Include(x => x.OrderNotes)
                                  .Where(x => orderIds.Contains(x.Id))
                              join payment in _queryRepository.Table<Ecommerce.Core.Domain.Payment>() on order.PaymentId equals (int?)payment.Id
                              into pays
                              from pay in pays.DefaultIfEmpty()

                              join shipment in _queryRepository.Table<Shipment>() on order.Id equals shipment.OrderId
                              into ships
                              from ship in ships.DefaultIfEmpty()

                              select new OrderModel()
                              {
                                  Id = order.Id,
                                  UserId = order.UserId,
                                  UserName = order.User.Name,
                                  ShipmentId = order.ShipmentId,
                                  AddressId = order.AddressId,
                                  Address = new OrderAddressModel
                                  {
                                      CountryName = order.Address.Country.Name,
                                      StateProvinceName = order.Address.StateProvince.Name,
                                      City = order.Address.City,
                                      Address1 = order.Address.Address1,
                                      ZipPostalCode = order.Address.ZipPostalCode,
                                      PhoneNumber = order.Address.PhoneNumber
                                  },
                                  AddressSnapshot = order.AddressSnapshot,
                                  DeliveryNote = order.OrderNotes
                                      .Where(n => n.DisplayToCustomer)
                                      .OrderBy(n => n.CreatedOnUtc)
                                      .Select(n => n.Note)
                                      .FirstOrDefault(),
                                  RecipientName = order.RecipientName,
                                  RecipientEmail = order.RecipientEmail,
                                  RecipientPhone = order.RecipientPhone,
                                  ShippingMethodId = order.ShippingMethodId,
                                  PayShippingNow = order.PayShippingNow,
                                  OrderStatusId = order.OrderStatusId,
                                  ShippingStatusId = order.ShippingStatusId,
                                  PaymentStatusId = order.PaymentStatusId,
                                  PaymentMethodId = order.PaymentMethodId,
                                  PaymentProviderId = order.PaymentProviderId,
                                  UserCurrencyType = order.UserCurrencyType,
                                  ShippingTax = order.ShippingTax,
                                  ShippingAmount = order.ShippingAmount,
                                  ShippingAmountTax = order.ShippingAmountTax,
                                  TaxAmount = order.TaxAmount,
                                  DiscountAmount = order.DiscountAmount,
                                  TotalAmount = order.TotalAmount,
                                  FinalPrice = order.FinalPrice,
                                  StoreCreditAmount = order.StoreCreditAmount,
                                  GiftWrap = order.GiftWrap,
                                  GiftWrapAmount = order.GiftWrapAmount,
                                  RefundedAmount = order.RefundedAmount,
                                  CustomerIp = order.CustomerIp,
                                  AllowStoringCreditCardNumber = order.AllowStoringCreditCardNumber,
                                  PaymentDateUtc = pay.PaymentDateUtc,
                                  Deleted = order.Deleted,
                                  CreatedOnUtc = order.CreatedOnUtc,
                                  TransactionTrackingCode = pay.TransactionTrackingCode,
                                  PaymentTrackingCode = pay.PaymentTrackingCode,
                                  TrackingNumber = ship.TrackingNumber,
                                  OrderNotes = order.OrderNotes
                                      .Where(x => x.DisplayToCustomer)
                                      .OrderBy(x => x.CreatedOnUtc)
                                      .Select(x => x.Note)
                                      .ToList(),
                                  VisibleOrderNotes = order.OrderNotes
                                      .Where(x => x.DisplayToCustomer)
                                      .OrderBy(x => x.CreatedOnUtc)
                                      .Select(x => new OrderNoteModel
                                      {
                                          Id = x.Id,
                                          Note = x.Note,
                                          UserId = x.UserId,
                                          OrderId = x.OrderId,
                                          IsRead = x.IsRead,
                                          DisplayToCustomer = x.DisplayToCustomer,
                                          CreatedOnUtc = x.CreatedOnUtc
                                      })
                                      .ToList(),
                                  Items = order.OrderItems.Select(x => new OrderItemModel()
                                  {
                                      Id = x.Id,
                                      OrderId = x.OrderId,
                                      ProductVariantId = x.ProductVariantId,
                                      ProductVariant = new Product.Core.Models.ProductVariantDisplayModel()
                                      {
                                          Id = x.ProductVariantId,
                                          SKU = x.ProductVariant.SKU,
                                          OldSellPrice = x.ProductVariant.OldSellPrice,
                                          ProductId = x.ProductVariant.ProductId,
                                          SellPrice = x.ProductVariant.SellPrice,
                                          ProductAttributes = x.ProductVariant.VariantAttributes.Select(v => new Product.Core.Models.ProductAttributeDisplayModel()
                                          {
                                              Id = v.Id,
                                              AttributeType = v.Attribute.AttributeType,
                                              Description = v.Attribute.Description,
                                              DisplayName = v.Attribute.DisplayName,
                                              DisplayOrder = v.Attribute.DisplayOrder,
                                              Key = v.Attribute.Key
                                          }).ToList(),
                                      },
                                      DiscountAmount = x.DiscountAmount,
                                      ProductImagePreview = new FileStorage.Core.Models.FileUploadModel(x.ProductVariant.Product.ImagePreview),
                                      ProductName = x.ProductVariant.Product.Name,
                                      Quantity = x.Quantity,
                                      TotalPrice = x.TotalPrice,
                                      TotalPriceTax = x.TotalPriceTax,
                                      UnitPrice = x.UnitPrice
                                  }).ToList()
                              }).ToListAsync();

            // Left joins can duplicate rows; keep first row per order id.
            var distinct = list
                .GroupBy(x => x.Id)
                .Select(g => g.First())
                .OrderByDescending(x => x.Id)
                .ToList();

            result.Data = new PaginatedList<OrderModel>(distinct, totalItems, pageIndex, pageSize);
            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="orderId"></param>
        /// <returns></returns>
        public async Task<Result<UserOrderStatisticsModel>> GetMyStatistics(int userId)
        {
            var result = new Result<UserOrderStatisticsModel>();

            var myOrders = _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                    .Where(x => x.UserId == userId && x.Deleted == false && x.PaymentStatusId == PaymentStatus.Paid).AsNoTracking();
            var myReviewsCount = _queryRepository.Table<Ecommerce.Core.Domain.ProductReview>()
                    .Where(x => x.UserId == userId).Count();

            result.Data = new UserOrderStatisticsModel()
            {
                OrdersCount = myOrders.Count(),
                OrdersTotalAmount = myOrders.Where(x => x.UserCurrencyType == _gateway.Settings.Unit).Sum(x => x.FinalPrice),
                ReviewsCount = myReviewsCount
            };

            return result;
        }

        /// <summary>
        /// Admin dashboard home overview (KPIs, series, recent orders/payments).
        /// Sales metrics use paid, non-deleted orders (FinalPrice).
        /// </summary>
        public async Task<Result<AdminDashboardOverviewModel>> GetAdminDashboardOverview()
        {
            var result = new Result<AdminDashboardOverviewModel>();
            var now = DateTime.UtcNow;
            var today = now.Date;
            var startOfThisWeek = today.AddDays(-6);
            var startOfThisMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var startOfLastMonth = startOfThisMonth.AddMonths(-1);
            var startOfThisYear = new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var startOfSeriesMonths = startOfThisMonth.AddMonths(-11);

            // Monetary aggregates use the current shop unit. Order counts and history include all units.
            var defaultCurrency = _gateway.Settings.Unit;
            var paidOrdersQuery = _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                .AsNoTracking()
                .Where(x => x.UserCurrencyType == defaultCurrency && !x.Deleted && x.PaymentStatusId == PaymentStatus.Paid);

            var allOrdersQuery = _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                .AsNoTracking()
                .Where(x => !x.Deleted);

            var totalSales = await paidOrdersQuery.SumAsync(x => (decimal?)x.FinalPrice) ?? 0m;
            var totalOrders = await allOrdersQuery.CountAsync();
            var totalUsers = await _queryRepository.Table<User>().CountAsync();
            var totalProducts = await _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                .CountAsync(x => !x.Deleted);

            var salesThisMonth = await paidOrdersQuery
                .Where(x => x.CreatedOnUtc >= startOfThisMonth)
                .SumAsync(x => (decimal?)x.FinalPrice) ?? 0m;
            var salesLastMonth = await paidOrdersQuery
                .Where(x => x.CreatedOnUtc >= startOfLastMonth && x.CreatedOnUtc < startOfThisMonth)
                .SumAsync(x => (decimal?)x.FinalPrice) ?? 0m;

            var ordersThisMonth = await allOrdersQuery
                .Where(x => x.CreatedOnUtc >= startOfThisMonth)
                .CountAsync();
            var ordersLastMonth = await allOrdersQuery
                .Where(x => x.CreatedOnUtc >= startOfLastMonth && x.CreatedOnUtc < startOfThisMonth)
                .CountAsync();

            var usersThisMonth = await _queryRepository.Table<User>()
                .CountAsync(x => x.RegisterDate != null && x.RegisterDate >= startOfThisMonth);
            var usersLastMonth = await _queryRepository.Table<User>()
                .CountAsync(x => x.RegisterDate != null && x.RegisterDate >= startOfLastMonth && x.RegisterDate < startOfThisMonth);

            var productsThisMonth = await _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                .CountAsync(x => !x.Deleted && x.CreatedOnUtc >= startOfThisMonth);
            var productsLastMonth = await _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                .CountAsync(x => !x.Deleted && x.CreatedOnUtc >= startOfLastMonth && x.CreatedOnUtc < startOfThisMonth);

            var extraSalesThisYear = await paidOrdersQuery
                .Where(x => x.CreatedOnUtc >= startOfThisYear)
                .SumAsync(x => (decimal?)x.FinalPrice) ?? 0m;
            var extraOrdersThisYear = await allOrdersQuery
                .Where(x => x.CreatedOnUtc >= startOfThisYear)
                .CountAsync();
            var extraUsersThisYear = await _queryRepository.Table<User>()
                .CountAsync(x => x.RegisterDate != null && x.RegisterDate >= startOfThisYear);
            var extraProductsThisYear = await _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                .CountAsync(x => !x.Deleted && x.CreatedOnUtc >= startOfThisYear);

            var thisWeekSales = await paidOrdersQuery
                .Where(x => x.CreatedOnUtc >= startOfThisWeek)
                .SumAsync(x => (decimal?)x.FinalPrice) ?? 0m;

            var seriesOrders = await paidOrdersQuery
                .Where(x => x.CreatedOnUtc >= startOfSeriesMonths)
                .Select(x => new { x.CreatedOnUtc, x.FinalPrice })
                .ToListAsync();

            // Also include unpaid orders for order-count series (day/month)
            var seriesAllOrders = await allOrdersQuery
                .Where(x => x.CreatedOnUtc >= startOfSeriesMonths)
                .Select(x => new { x.CreatedOnUtc })
                .ToListAsync();


            var ordersByDay = new List<DashboardSeriesPointModel>();
            var salesByDay = new List<DashboardSeriesPointModel>();
            for (var i = 0; i < 7; i++)
            {
                var day = startOfThisWeek.AddDays(i);
                var dayEnd = day.AddDays(1);
                var dayLabel = day.ToString("ddd");
                ordersByDay.Add(new DashboardSeriesPointModel
                {
                    Label = dayLabel,
                    Date = day,
                    Value = seriesAllOrders.Count(x => x.CreatedOnUtc >= day && x.CreatedOnUtc < dayEnd)
                });
                salesByDay.Add(new DashboardSeriesPointModel
                {
                    Label = dayLabel,
                    Date = day,
                    Value = seriesOrders
                        .Where(x => x.CreatedOnUtc >= day && x.CreatedOnUtc < dayEnd)
                        .Sum(x => x.FinalPrice)
                });
            }

            var ordersByMonth = new List<DashboardSeriesPointModel>();
            var salesByMonth = new List<DashboardSeriesPointModel>();
            for (var i = 0; i < 12; i++)
            {
                var monthStart = startOfSeriesMonths.AddMonths(i);
                var monthEnd = monthStart.AddMonths(1);
                var monthLabel = monthStart.ToString("MMM");
                ordersByMonth.Add(new DashboardSeriesPointModel
                {
                    Label = monthLabel,
                    Date = monthStart,
                    Value = seriesAllOrders.Count(x => x.CreatedOnUtc >= monthStart && x.CreatedOnUtc < monthEnd)
                });
                salesByMonth.Add(new DashboardSeriesPointModel
                {
                    Label = monthLabel,
                    Date = monthStart,
                    Value = seriesOrders
                        .Where(x => x.CreatedOnUtc >= monthStart && x.CreatedOnUtc < monthEnd)
                        .Sum(x => x.FinalPrice)
                });
            }

            // Paid / Authorized / partially refunded, or any order with a successful payment row
            var recentPaidOrders = await allOrdersQuery
                .Where(x =>
                    x.PaymentStatusId == PaymentStatus.Paid ||
                    x.PaymentStatusId == PaymentStatus.Authorized ||
                    x.PaymentStatusId == PaymentStatus.PartiallyRefunded ||
                    x.Payments.Any(p => !p.Deleted && p.Status == PaymentStatus.Paid))
                .OrderByDescending(x => x.Id)
                .Take(10)
                .Select(x => new AdminDashboardRecentOrderModel
                {
                    Id = x.Id,
                    UserName = x.User != null ? x.User.Name : null,
                    OrderStatusId = x.OrderStatusId,
                    PaymentStatusId = x.PaymentStatusId,
                    FinalPrice = x.FinalPrice,
                    UserCurrencyType = x.UserCurrencyType,
                    CreatedOnUtc = x.CreatedOnUtc
                })
                .ToListAsync();

            var recentOrders = await allOrdersQuery
                .OrderByDescending(x => x.Id)
                .Take(10)
                .Select(x => new AdminDashboardRecentOrderModel
                {
                    Id = x.Id,
                    UserName = x.User != null ? x.User.Name : null,
                    OrderStatusId = x.OrderStatusId,
                    PaymentStatusId = x.PaymentStatusId,
                    FinalPrice = x.FinalPrice,
                    UserCurrencyType = x.UserCurrencyType,
                    CreatedOnUtc = x.CreatedOnUtc
                })
                .ToListAsync();

            var recentPayments = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                .AsNoTracking()
                .Where(x => !x.Deleted)
                .OrderByDescending(x => x.Id)
                .Take(5)
                .Select(x => new AdminDashboardRecentPaymentModel
                {
                    Id = x.Id,
                    OrderId = x.OrderId,
                    Purpose = x.Purpose,
                    Amount = x.Amount,
                    Status = x.Status,
                    CreatedOnUtc = x.CreatedOnUtc,
                    PaymentDateUtc = x.PaymentDateUtc
                })
                .ToListAsync();

            var ordersByStatusRaw = await allOrdersQuery
                .GroupBy(x => x.OrderStatusId)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();
            var ordersByStatus = ordersByStatusRaw
                .OrderBy(x => (int)x.Status)
                .Select(x => new DashboardBreakdownPointModel
                {
                    Key = x.Status.ToString(),
                    Label = x.Status.ToString(),
                    Value = x.Count
                })
                .ToList();

            var paymentsByPurposeRaw = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                .AsNoTracking()
                .Where(x => !x.Deleted && x.Status == PaymentStatus.Paid)
                .Where(x => (x.Order != null && x.Order.UserCurrencyType == defaultCurrency) ||
                    (x.CreditTopUp != null && x.CreditTopUp.CurrencyType == defaultCurrency) ||
                    (x.GiftCardPurchase != null && x.GiftCardPurchase.CurrencyType == defaultCurrency))
                .GroupBy(x => x.Purpose)
                .Select(g => new { Purpose = g.Key, Amount = g.Sum(p => p.Amount) })
                .ToListAsync();
            var paymentsByPurpose = paymentsByPurposeRaw
                .OrderBy(x => (byte)x.Purpose)
                .Select(x => new DashboardBreakdownPointModel
                {
                    Key = x.Purpose.ToString(),
                    Label = x.Purpose.ToString(),
                    Value = x.Amount
                })
                .ToList();

            var startOfTopProducts = today.AddDays(-30);
            var topProductsBySales = await _queryRepository.Table<OrderItem>()
                .AsNoTracking()
                .Where(oi =>
                    !oi.Order.Deleted &&
                    oi.Order.PaymentStatusId == PaymentStatus.Paid &&
                    oi.Order.UserCurrencyType == defaultCurrency &&
                    oi.Order.CreatedOnUtc >= startOfTopProducts)
                .GroupBy(oi => new
                {
                    oi.ProductVariant.ProductId,
                    oi.ProductVariant.Product.Name
                })
                .Select(g => new DashboardTopProductPointModel
                {
                    ProductId = g.Key.ProductId,
                    Label = g.Key.Name,
                    Value = g.Sum(x => x.TotalPrice)
                })
                .OrderByDescending(x => x.Value)
                .Take(8)
                .ToListAsync();

            result.Data = new AdminDashboardOverviewModel
            {
                TotalProducts = totalProducts,
                TotalUsers = totalUsers,
                TotalOrders = totalOrders,
                TotalSales = totalSales,
                ProductsChangePercent = CalcChangePercent(productsThisMonth, productsLastMonth),
                UsersChangePercent = CalcChangePercent(usersThisMonth, usersLastMonth),
                OrdersChangePercent = CalcChangePercent(ordersThisMonth, ordersLastMonth),
                SalesChangePercent = CalcChangePercent(salesThisMonth, salesLastMonth),
                ExtraProductsThisYear = extraProductsThisYear,
                ExtraUsersThisYear = extraUsersThisYear,
                ExtraOrdersThisYear = extraOrdersThisYear,
                ExtraSalesThisYear = extraSalesThisYear,
                ThisWeekSales = thisWeekSales,
                DefaultCurrencyType = defaultCurrency,
                OrdersByDay = ordersByDay,
                SalesByDay = salesByDay,
                OrdersByMonth = ordersByMonth,
                SalesByMonth = salesByMonth,
                OrdersByStatus = ordersByStatus,
                PaymentsByPurpose = paymentsByPurpose,
                TopProductsBySales = topProductsBySales,
                RecentPaidOrders = recentPaidOrders,
                RecentOrders = recentOrders,
                RecentPayments = recentPayments
            };

            return result;
        }

        private static decimal CalcChangePercent(decimal current, decimal previous)
        {
            if (previous == 0)
                return current > 0 ? 100m : 0m;
            return Math.Round((current - previous) / previous * 100m, 1);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="orderId"></param>
        /// <returns></returns>
        public async Task<Result<OrderModel>> GetMyOrderById(int userId, int orderId)
        {
            var result = new Result<OrderModel>();

            var order = await (from o in _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                    .Include(x => x.User)
                    .Include(x => x.OrderNotes)
                    .Where(x => x.Id == orderId && x.UserId == userId)
                               join payment in _queryRepository.Table<Ecommerce.Core.Domain.Payment>() on o.PaymentId equals (int?)payment.Id
                               into pays
                               from pay in pays.DefaultIfEmpty()
                               join shipment in _queryRepository.Table<Shipment>() on o.Id equals shipment.OrderId
                               into ships
                               from ship in ships.DefaultIfEmpty()
                               select new OrderModel()
                               {
                                   Id = o.Id,
                                   UserId = o.UserId,
                                   UserName = o.User.Name,
                                   ShipmentId = o.ShipmentId,
                                   AddressId = o.AddressId,
                                   Address = new OrderAddressModel
                                   {
                                       CountryName = o.Address.Country.Name,
                                       StateProvinceName = o.Address.StateProvince.Name,
                                       City = o.Address.City,
                                       Address1 = o.Address.Address1,
                                       ZipPostalCode = o.Address.ZipPostalCode,
                                       PhoneNumber = o.Address.PhoneNumber
                                   },
                                   AddressSnapshot = o.AddressSnapshot,
                                   DeliveryNote = o.OrderNotes
                                       .Where(n => n.DisplayToCustomer)
                                       .OrderBy(n => n.CreatedOnUtc)
                                       .Select(n => n.Note)
                                       .FirstOrDefault(),
                                   RecipientName = o.RecipientName,
                                   RecipientEmail = o.RecipientEmail,
                                   RecipientPhone = o.RecipientPhone,
                                   ShippingMethodId = o.ShippingMethodId,
                                   PayShippingNow = o.PayShippingNow,
                                   OrderStatusId = o.OrderStatusId,
                                   ShippingStatusId = o.ShippingStatusId,
                                   PaymentStatusId = o.PaymentStatusId,
                                   PaymentMethodId = o.PaymentMethodId,
                                   PaymentProviderId = o.PaymentProviderId,
                                   UserCurrencyType = o.UserCurrencyType,
                                   ShippingTax = o.ShippingTax,
                                   ShippingAmount = o.ShippingAmount,
                                   ShippingAmountTax = o.ShippingAmountTax,
                                   TaxAmount = o.TaxAmount,
                                   DiscountAmount = o.DiscountAmount,
                                   TotalAmount = o.TotalAmount,
                                   FinalPrice = o.FinalPrice,
                                   StoreCreditAmount = o.StoreCreditAmount,
                                   GiftWrap = o.GiftWrap,
                                   GiftWrapAmount = o.GiftWrapAmount,
                                   RefundedAmount = o.RefundedAmount,
                                   CustomerIp = o.CustomerIp,
                                   AllowStoringCreditCardNumber = o.AllowStoringCreditCardNumber,
                                   Deleted = o.Deleted,
                                   CreatedOnUtc = o.CreatedOnUtc,
                                   PaymentDateUtc = pay.PaymentDateUtc,
                                   TransactionTrackingCode = pay.TransactionTrackingCode,
                                   PaymentTrackingCode = pay.PaymentTrackingCode,
                                   TrackingNumber = ship.TrackingNumber,
                                   OrderNotes = o.OrderNotes
                                       .Where(x => x.DisplayToCustomer)
                                       .OrderBy(x => x.CreatedOnUtc)
                                       .Select(x => x.Note)
                                       .ToList(),
                                   VisibleOrderNotes = o.OrderNotes
                                       .Where(x => x.DisplayToCustomer)
                                       .OrderBy(x => x.CreatedOnUtc)
                                       .Select(x => new OrderNoteModel
                                       {
                                           Id = x.Id,
                                           Note = x.Note,
                                           UserId = x.UserId,
                                           OrderId = x.OrderId,
                                           IsRead = x.IsRead,
                                           DisplayToCustomer = x.DisplayToCustomer,
                                           CreatedOnUtc = x.CreatedOnUtc
                                       })
                                       .ToList()
                               }).FirstOrDefaultAsync();

            if (order is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["OrderNotFound"];
                return result;
            }

            result.Data = order;
            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="orderId"></param>
        /// <returns></returns>
        public async Task<Result<List<OrderItemModel>>> GetMyOrderItems(int userId, int orderId)
        {
            var result = new Result<List<OrderItemModel>>();

            var orderExists = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                .AnyAsync(x => x.Id == orderId && x.UserId == userId);

            if (!orderExists)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["OrderNotFound"];
                return result;
            }

            var items = await _queryRepository.Table<OrderItem>()
                .Include(x => x.ProductVariant)
                .Where(x => x.OrderId == orderId)
                .Select(x => new OrderItemModel()
                {
                    Id = x.Id,
                    OrderId = x.OrderId,
                    ProductVariantId = x.ProductVariantId,
                    ProductName = x.ProductVariant.Product.Name,
                    Quantity = x.Quantity,
                    UnitPrice = x.UnitPrice,
                    DiscountAmount = x.DiscountAmount,
                    TotalPrice = x.TotalPrice,
                    TotalPriceTax = x.TotalPriceTax,
                }).ToListAsync();

            result.Data = items;
            return result;
        }

        /// <summary>
        /// Creates a checkout order, then either redirects to the gateway or settles with store credit.
        ///
        /// High-level flow (review checklist):
        /// 1) Validate/merge cart lines; load variants; overwrite UnitPrice with server SellPrice.
        /// 2) DB transaction: address → insert Order → discount → FinalPrice/shipping →
        ///    clamp StoreCreditAmount → order items → inventory (reserve or COD deduct) → COMMIT.
        /// 3) AFTER commit: Reserve wallet (Available→Reserved) if StoreCreditAmount &gt; 0.
        ///    On reserve failure → cancel the pending order (release stock) and abort.
        /// 4) PreparePaymentForOrder:
        ///    - gatewayAmount = FinalPrice − StoreCreditAmount
        ///    - if gatewayAmount == 0 → FinalizeOrderPaidWithoutGatewayAsync (stock→Capture→Paid)
        ///    - The configured provider charges the remainder after any eligible store credit.
        ///
        /// Money fields:
        /// - FinalPrice = goods after discount (+ shipping if PayShippingNow); NOT reduced by credit.
        /// - StoreCreditAmount = wallet tender applied to this order (≤ FinalPrice, ≤ available).
        /// - Customer pays gateway = FinalPrice − StoreCreditAmount (see GetGatewayAmount).
        ///
        /// Stock at this stage (non-COD): ReservedQuantity ↑ only. Sale (Stock↓) happens later
        /// in FinalizeOrderPaidWithoutGatewayAsync or ConfirmOrder — never mark Paid here.
        /// </summary>
        public async Task<Result<PreparePaymentModel>> CreateOrder(int userId, CreateOrderRequest request)
        {
            var result = new Result<PreparePaymentModel>();

            // ── 1. Cart input ────────────────────────────────────────────────
            if (request.Items == null || request.Items.Count == 0)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _sharedlocalizer["OrderHaveNotItems"];
                return result;
            }

            var settings = _gateway.Settings;
            // A stale checkout must not order a disabled or repriced wrapping service.
            if (request.GiftWrap && (!settings.GiftWrapEnabled ||
                request.ExpectedGiftWrapAmount is decimal expectedWrap && expectedWrap != settings.Wrap))
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _sharedlocalizer["GiftWrapChanged"] };

            // Reject stale shipping selections before creating an order or reserving any stock.
            if (request.ShippingRevision != null && request.ShippingRevision != _shipping.Revision)
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _sharedlocalizer["ShippingSettingsChanged"] };
            if (!_shipping.Available || (request.ShippingMethodId.HasValue && request.ShippingMethodId != _shipping.Settings.Method))
                return new() { Status = ResultStatusEnum.InvalidValidation, Message = _sharedlocalizer["ShippingUnavailable"] };

            // Reject stale provider selections before reserving inventory.
            if (_gateway.Method is not { } method || _gateway.Provider is not { } provider ||
                (request.PaymentProviderId.HasValue && request.PaymentProviderId != provider) || (request.PaymentMethodId.HasValue && request.PaymentMethodId != method))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _sharedlocalizer["CheckoutPaymentSettingsChanged"];
                return result;
            }

            // Same variant may appear twice in the payload; merge so one stock/price check covers the full qty.
            request.Items = request.Items
                .GroupBy(x => x.ProductVariantId)
                .Select(g => new CreateOrderItemRequest
                {
                    ProductVariantId = g.Key,
                    Quantity = g.Sum(x => x.Quantity),
                    UnitPrice = 0
                })
                .ToList();

            if (request.Items.Any(x => x.Quantity <= 0))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _sharedlocalizer["OrderHaveNotItems"];
                return result;
            }

            // ── 2. Variants + server-side prices ─────────────────────────────
            // Client UnitPrice is ignored (anti-tamper). Discount / FinalPrice math uses SellPrice only.
            var variantIds = request.Items.Select(x => x.ProductVariantId).Distinct().ToList();
            var variants = await _queryRepository.Table<ProductVariant>()
                .Include(x => x.Product.ProductCategories)
                .Include(x => x.Product.ProductManufacturers)
                .Include(x => x.Product)
                .Include(x => x.ProductInventory)
                .Where(x => variantIds.Contains(x.Id))
                .ToListAsync();

            foreach (var item in request.Items)
            {
                var variant = variants.FirstOrDefault(x => x.Id == item.ProductVariantId);
                if (variant == null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["ProductVariantNotFound"];
                    return result;
                }

                // Compare the catalog currency before reserving stock. Checkout does not convert prices.
                if (variant.Product.CurrencyType != settings.Unit)
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["ProductCurrencyMismatch"];
                    return result;
                }
                item.UnitPrice = variant.SellPrice;
            }

            // Subtotal before discount/shipping; stored as Order.TotalAmount.
            var serverSubtotal = request.Items.Sum(x => x.UnitPrice * x.Quantity);

            // ── 3. Order write transaction ───────────────────────────────────
            // Everything until Commit keeps the order invisible to other DbContexts / PaymentService.
            Ecommerce.Core.Domain.Order createdOrder;
            using var transaction = await _commandRepository.BeginTransactionAsync();

            Console.WriteLine("[BeginTransactionAsync] :BeginTransactionAsync");
            try
            {
                // ── 3a. Shipping address (must belong to this user) ──────────
                if (!request.AddressId.HasValue)
                {
                    transaction.Rollback();
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["AddressNotFound"];
                    return result;
                }

                var address = await _queryRepository.Table<Address>()
                    .Include(a => a.Country).Include(a => a.StateProvince)
                    .FirstOrDefaultAsync(a => a.Id == request.AddressId.Value && a.UserId == userId);

                if (address is null)
                {
                    transaction.Rollback();
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["AddressNotFound"];
                    return result;
                }

                // Snapshot so later address edits do not rewrite historical order labels.
                var addressSnapshot = FormatAddress(
                    address,
                    request.RecipientName,
                    request.RecipientPhone,
                    request.OrderNote);

                Console.WriteLine("[AddressId] :Addressed");

                // ── 3b. Insert Order shell ───────────────────────────────────
                // COD: Processing + Authorized (stock deducted below).
                // Online / credit: Pending + Pending until Finalize or ConfirmOrder.
                // StoreCreditAmount is still 0 here; set after FinalPrice is known.
                var currentDatetime = DateTime.UtcNow;
                var order = new Ecommerce.Core.Domain.Order()
                {
                    UserId = userId,
                    CustomerIp = request.CustomerIp,
                    AddressId = request.AddressId,
                    AddressSnapshot = addressSnapshot,
                    RecipientName = string.IsNullOrWhiteSpace(request.RecipientName) ? null : request.RecipientName.Trim(),
                    RecipientEmail = string.IsNullOrWhiteSpace(request.RecipientEmail) ? null : request.RecipientEmail.Trim(),
                    RecipientPhone = string.IsNullOrWhiteSpace(request.RecipientPhone) ? null : request.RecipientPhone.Trim(),
                    ShippingMethodId = _shipping.Settings.Method,
                    PaymentMethodId = method,
                    PaymentProviderId = provider,
                    OrderStatusId = method == PaymentMethod.CashOnDelivery ? OrderStatus.Processing : OrderStatus.Pending,

                    ShippingStatusId = ShippingStatus.NotYetShipped,
                    PaymentStatusId = method == PaymentMethod.CashOnDelivery ? PaymentStatus.Authorized : PaymentStatus.Pending,
                    UserCurrencyType = settings.Unit,
                    TotalAmount = serverSubtotal,
                    FinalPrice = serverSubtotal,
                    CreatedOnUtc = currentDatetime
                };

                Console.WriteLine("[order] :ordered");

                // Need order.Id before notes / discounts / items / inventory txs.
                await _commandRepository.InsertAsync(order);
                await _commandRepository.SaveChangesAsync();
                createdOrder = order;

                Console.WriteLine("[order] :SaveChangesAsync");

                // ── 3c. Optional customer-visible order note ─────────────────
                if (!string.IsNullOrEmpty(request.OrderNote?.Trim()))
                {
                    var orderNote = new Ecommerce.Core.Domain.OrderNote()
                    {
                        OrderId = order.Id,
                        UserId = userId,
                        Note = request.OrderNote,
                        IsRead = false,
                        DisplayToCustomer = true,
                        CreatedOnUtc = currentDatetime
                    };

                    await _commandRepository.InsertAsync(orderNote);
                    await _commandRepository.SaveChangesAsync();
                }

                // ── 3d. Discount (optional) ──────────────────────────────────
                // Builds per-line itemDiscounts and totalOrderDiscount.
                // Eligibility depends on DiscountType (coupon / order total / products / categories / manufacturers).
                // Does NOT touch store credit — credit is applied later against FinalPrice.
                var itemDiscounts = new Dictionary<int, decimal>();
                decimal totalOrderDiscount = 0;
                if (request.DiscountId != null)
                {
                    var discount = await _queryRepository.Table<Discount>()
                        .Include(x => x.DiscountProducts)
                        .Include(x => x.DiscountCategories)
                        .Include(x => x.DiscountManufacturers)
                        .FirstOrDefaultAsync(x => x.Id == request.DiscountId.Value);

                    if (discount != null && discount.IsActive)
                    {
                        // Window + usage caps (global N times, or N times per customer).
                        if (discount.StartDateUtc != null && discount.StartDateUtc > currentDatetime)
                        {
                            transaction.Rollback();
                            result.Status = ResultStatusEnum.NotFound;
                            result.Message = _sharedlocalizer["DiscountDateExpired"];
                            return result;
                        }

                        if (discount.EndDateUtc != null && discount.EndDateUtc < currentDatetime)
                        {
                            transaction.Rollback();
                            result.Status = ResultStatusEnum.NotFound;
                            result.Message = _sharedlocalizer["DiscountDateExpired"];
                            return result;
                        }

                        if (discount.DiscountLimitationId == DiscountLimitationType.NTimesOnly)
                        {
                            var discountUsedTimes = _queryRepository.Table<OrderDiscount>().Where(x => x.DiscountId == discount.Id).Count();
                            if (discountUsedTimes >= discount.LimitationTimes)
                            {
                                transaction.Rollback();
                                result.Status = ResultStatusEnum.NotFound;
                                result.Message = _sharedlocalizer["DiscountLimitExpired"];
                                return result;
                            }
                        }

                        if (discount.DiscountLimitationId == DiscountLimitationType.NTimesPerCustomer)
                        {
                            var discountUserCount = _queryRepository.Table<OrderDiscount>().Where(x => x.DiscountId == discount.Id && x.Order.UserId == userId).Count();
                            if (discountUserCount >= discount.LimitationTimes)
                            {
                                transaction.Rollback();
                                result.Status = ResultStatusEnum.NotFound;
                                result.Message = _sharedlocalizer["DiscountLimitExpired"];
                                return result;
                            }
                        }

                        // Which line items the coupon applies to.
                        var eligibleItems = new List<(int ProductVariantId, decimal ItemTotal)>();
                        foreach (var item in request.Items)
                        {
                            var variant = variants.FirstOrDefault(x => x.Id == item.ProductVariantId);
                            if (variant == null) continue;

                            bool isEligible = discount.DiscountTypeId switch
                            {
                                DiscountType.AssignedToCouponCode => true,
                                DiscountType.AssignedToOrderTotal => !discount.OrderTotal.HasValue || order.TotalAmount >= discount.OrderTotal.Value,
                                DiscountType.AssignedToProducts => discount.DiscountProducts.Any(p => p.ProductId == variant.ProductId),
                                DiscountType.AssignedToCategories => variant.Product != null && variant.Product.ProductCategories.Any(pc => discount.DiscountCategories.Any(dc => dc.CategoryId == pc.CategoryId)),
                                DiscountType.AssignedToManufacturers => variant.Product != null && variant.Product.ProductManufacturers.Any(pm => discount.DiscountManufacturers.Any(dm => dm.ManufacturerId == pm.ManufacturerId)),
                                _ => true
                            };

                            if (isEligible)
                            {
                                var itemTotal = item.UnitPrice * item.Quantity;
                                eligibleItems.Add((item.ProductVariantId, itemTotal));
                            }
                        }

                        var eligibleSubtotal = eligibleItems.Sum(x => x.ItemTotal);
                        if (eligibleSubtotal > 0)
                        {
                            // Percentage or fixed amount, then cap by MaximumDiscountAmount and eligibleSubtotal.
                            decimal discountAmount = 0;
                            if (discount.UsePercentage)
                            {
                                discountAmount = eligibleSubtotal * discount.DiscountPercentage!.Value / 100;
                            }
                            else
                            {
                                discountAmount = discount.DiscountAmount!.Value;
                            }

                            if (discount.MaximumDiscountAmount.HasValue && discountAmount > discount.MaximumDiscountAmount.Value)
                            {
                                discountAmount = discount.MaximumDiscountAmount.Value;
                            }

                            if (discountAmount > eligibleSubtotal)
                            {
                                discountAmount = eligibleSubtotal;
                            }

                            // Split discount across eligible lines by proportion; fix rounding on first line.
                            var eligibleTotal = eligibleSubtotal;
                            foreach (var (productVariantId, itemTotal) in eligibleItems)
                            {
                                var proportion = itemTotal / eligibleTotal;
                                var itemDiscount = Math.Round(discountAmount * proportion, 2);
                                itemDiscounts[productVariantId] = itemDiscount;
                            }

                            var sumItemDiscounts = itemDiscounts.Values.Sum();
                            if (itemDiscounts.Any() && Math.Abs(sumItemDiscounts - discountAmount) > 0.01m)
                            {
                                var diff = discountAmount - sumItemDiscounts;
                                var firstKey = itemDiscounts.Keys.First();
                                itemDiscounts[firstKey] = Math.Round(itemDiscounts[firstKey] + diff, 2);
                            }

                            totalOrderDiscount = discountAmount;
                        }
                    }
                }

                order.DiscountAmount = totalOrderDiscount;

                Console.WriteLine("[totalOrderDiscount] :" + totalOrderDiscount);

                // ── 3e. FinalPrice + shipping + gift wrap ─────────────────────
                // FinalPrice = TotalAmount − discount [+ shipping if pay now] [+ wrap if charged].
                // IMPORTANT: store credit is NOT subtracted from FinalPrice — it is a separate tender.
                order.FinalPrice = order.TotalAmount - totalOrderDiscount;

                // Persist the original quote. Retries use these amounts even if shop rates change.
                var shipping = _shipping.Calculate(order.FinalPrice, request.PayShippingNow);
                order.ShippingAmount = shipping.Fee;
                order.PayShippingNow = shipping.PayNow;
                order.FinalPrice += shipping.DueNow;

                order.GiftWrap = request.GiftWrap;
                order.GiftWrapAmount = request.GiftWrap
                    ? settings.Wrap
                    : 0m;
                if (order.GiftWrapAmount > 0)
                    order.FinalPrice += order.GiftWrapAmount;

                Console.WriteLine("[FinalPrice] :" + order.FinalPrice);

                // Client must have computed the same FinalPrice (pre-credit) or we abort.
                // Precision follows the order currency, independently of the selected gateway.
                var fractional = order.UserCurrencyType is CurrencyType.Dollar or CurrencyType.Euro;
                if (fractional)
                    order.FinalPrice = Math.Round(order.FinalPrice, 2, MidpointRounding.AwayFromZero);
                if (fractional ? order.FinalPrice != Math.Round(request.FinalPrice, 2, MidpointRounding.AwayFromZero)
                    : order.FinalPrice.ToFixed() != request.FinalPrice.ToFixed())
                {

                    Console.WriteLine("[order.FinalPrice.ToFixed() != request.FinalPrice.ToFixed()] :");
                    transaction.Rollback();
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["FinalPriceNotMatch"];
                    return result;
                }

                // ── 3f. Store credit tender (clamp; do not Capture yet) ───────
                // Rules:
                // - COD + credit → rejected (wallet + cash-on-delivery not combined).
                // - requestedCredit must be ≤ AvailableBalance (checked here; Reserve re-checks later).
                // - StoreCreditAmount = min(requested, FinalPrice) — never more than the order owes.
                // - Wallet is NOT Reserved inside this transaction; Reserve runs after COMMIT
                //   so OrderId exists for FK and PaymentService can see the order.
                // - Capture happens later: Finalize (full credit) or ConfirmOrder (mix + gateway OK).
                var requestedCredit = Math.Round(Math.Max(0, request.StoreCreditAmount), fractional ? 2 : 0, MidpointRounding.AwayFromZero);
                if (requestedCredit > 0 && method == PaymentMethod.CashOnDelivery)
                {
                    transaction.Rollback();
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["StoreCreditNotAllowedWithCod"];
                    return result;
                }

                // Validate against the final server-calculated total, including delivery.
                if (requestedCredit > 0 && !_gateway.Wallet.CanApply(requestedCredit,
                    Math.Round(order.FinalPrice, fractional ? 2 : 0, MidpointRounding.AwayFromZero)))
                {
                    transaction.Rollback();
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["WalletCreditUnavailable"];
                    return result;
                }

                if (requestedCredit > 0)
                {
                    var balanceResult = await _creditService.GetBalanceAsync(userId);
                    // Compare the exact balance so a fractional wallet cannot be rounded up or down.
                    var available = balanceResult.Data?.AvailableBalance ?? 0m;
                    if (available < requestedCredit)
                    {
                        transaction.Rollback();
                        result.Status = ResultStatusEnum.InvalidValidation;
                        result.Message = _sharedlocalizer["StoreCreditInsufficient"];
                        return result;
                    }

                    // Only the remainder is charged through the gateway.
                    order.StoreCreditAmount = Math.Min(requestedCredit, Math.Round(order.FinalPrice, fractional ? 2 : 0, MidpointRounding.AwayFromZero));
                }
                else
                {
                    order.StoreCreditAmount = 0;
                }

                _commandRepository.Update(order);
                await _commandRepository.SaveChangesAsync();

                Console.WriteLine("[order] : Updated");

                // ── 3g. OrderDiscount usage row (for N-times limits) ──────────
                if (totalOrderDiscount > 0 && request.DiscountId.HasValue)
                {
                    await _commandRepository.InsertAsync(new OrderDiscount
                    {
                        DiscountId = request.DiscountId.Value,
                        OrderId = order.Id,
                        CreatedOnUtc = currentDatetime
                    });
                    await _commandRepository.SaveChangesAsync();
                }

                // ── 3h. Line items ───────────────────────────────────────────
                // Line TotalPrice already has that line's share of discount applied.
                var orderItems = request.Items.Select(item =>
                {
                    var discountForItem = itemDiscounts.ContainsKey(item.ProductVariantId) ? itemDiscounts[item.ProductVariantId] : 0;
                    var itemTotal = item.UnitPrice * item.Quantity;
                    return new OrderItem()
                    {
                        OrderId = order.Id,
                        ProductVariantId = item.ProductVariantId,
                        DiscountId = discountForItem > 0 ? request.DiscountId : null,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        TotalPrice = itemTotal - discountForItem,
                        TotalPriceTax = 0,
                        DiscountAmount = discountForItem,
                    };
                }).ToList();

                await _commandRepository.InsertRangeAsync(orderItems);
                await _commandRepository.SaveChangesAsync();

                Console.WriteLine("[orderItems] : orderItems");

                // ── 3i. Inventory ────────────────────────────────────────────
                // available = StockQuantity − ReservedQuantity.
                // COD: sell immediately (Stock ↓).
                // Online / credit / mix: only Reserved ↑ — stock stays until payment settles
                // (FinalizeOrderPaidWithoutGatewayAsync or ConfirmOrder ApplyReservedStockAsSoldAsync).
                // If any line lacks stock → rollback whole order.
                foreach (var item in orderItems)
                {

                    Console.WriteLine("[item] : " + item.Id);

                    var inventory = variants.FirstOrDefault(x => x.ProductInventory.VariantId == item.ProductVariantId)?.ProductInventory;

                    if (inventory != null)
                    {
                        var available = inventory.StockQuantity - inventory.ReservedQuantity;
                        if (available < item.Quantity)
                        {

                            Console.WriteLine("[available < item.Quantity] : " + item.Id);

                            transaction.Rollback();
                            result.Status = ResultStatusEnum.InsufficientStock;
                            var productVariant = variants.FirstOrDefault(x => x.Id == item.ProductVariantId);
                            result.Message = _sharedlocalizer["InsufficientStock",
                                productVariant?.Product?.Name ?? item.ProductVariantId.ToString(),
                                productVariant?.SKU ?? ""];
                            return result;
                        }
                        if (method == PaymentMethod.CashOnDelivery)
                        {
                            // COD: treat as sold now (Authorized).
                            inventory.StockQuantity -= item.Quantity;
                        }
                        else
                        {
                            // Hold units until gateway verify or credit-only finalize.
                            inventory.ReservedQuantity += item.Quantity;
                        }
                        _commandRepository.Update(inventory);

                        var inventoryTransaction = new ProductInventoryTransaction
                        {
                            ProductInventoryId = inventory.Id,
                            TransactionType = TransactionType.Sale,
                            StockQuantity = method == PaymentMethod.CashOnDelivery ? -item.Quantity : 0,
                            ReservedQuantity = method == PaymentMethod.CashOnDelivery ? 0 : item.Quantity,
                            CreatedDatetime = currentDatetime
                        };
                        await _commandRepository.InsertAsync(inventoryTransaction);
                    }
                    else
                    {
                        var productVariant = variants.FirstOrDefault(x => x.Id == item.ProductVariantId);
                        result.Status = ResultStatusEnum.Failed;
                        result.Message = _sharedlocalizer["InventoryNotFound",
                            productVariant?.Product?.Name ?? item.ProductVariantId.ToString(),
                            productVariant?.SKU ?? ""];
                        transaction.Rollback();
                        return result;
                    }
                }

                await _commandRepository.SaveChangesAsync();
                await transaction.CommitAsync();
                // Order + reserved stock (+ StoreCreditAmount column) are durable from here.
            }
            catch (Exception e)
            {
                transaction.Rollback();
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }

            // ── 4. Reserve wallet AFTER commit ───────────────────────────────
            // Why after commit?
            // - PaymentService uses another DbContext; uncommitted Order rows break FK_Payment_Order.
            // - ReserveForOrderAsync needs a committed OrderId on StoreCreditTransaction.
            // Effect: AvailableBalance ↓, ReservedBalance ↑ (ledger type Reserve).
            // Failure: cancel pending order (un-reserve stock) so we never leave a stuck Pending order
            // with no wallet hold and no payment.
            // NOTE: this is Reserve only — Capture (Available permanently spent) is NOT done here.
            if (createdOrder.StoreCreditAmount > 0)
            {
                var reserveResult = await _creditService.ReserveForOrderAsync(
                    userId,
                    createdOrder.Id,
                    createdOrder.StoreCreditAmount);
                if (!reserveResult.Succeeded)
                {
                    var toCancel = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                        .Include(x => x.OrderItems)
                        .FirstOrDefaultAsync(x => x.Id == createdOrder.Id);
                    if (toCancel != null)
                        await CancelPendingOrderInternalAsync(toCancel);

                    result.Status = reserveResult.Status;
                    result.Message = reserveResult.Message;
                    result.Errors = reserveResult.Errors;
                    return result;
                }
            }

            // ── 5. Payment prep / credit-only settle ─────────────────────────
            // PreparePaymentForOrder branches on GetGatewayAmount(order) = FinalPrice − StoreCreditAmount:
            // - 0 → FinalizeOrderPaidWithoutGatewayAsync (stock sold → Capture credit → Paid)
            // - >0 → create a payment with the selected provider for gateway amount only; credit stays Reserved until ConfirmOrder
            // - COD already Authorized above → returns OrderId without gateway
            return await PreparePaymentForOrder(createdOrder);
        }

        // Retries use the original order currency precision even after the shop changes providers.
        private static decimal GetGatewayAmount(Ecommerce.Core.Domain.Order order) =>
            Math.Max(0, Math.Round(order.FinalPrice - order.StoreCreditAmount,
                order.UserCurrencyType is CurrencyType.Dollar or CurrencyType.Euro ? 2 : 0, MidpointRounding.AwayFromZero));

        /// <summary>
        /// Converts CreateOrder reservations into a completed sale (Stock ↓, Reserved ↓).
        /// Caller owns the ambient command transaction / SaveChanges.
        /// </summary>
        private async Task ApplyReservedStockAsSoldAsync(IEnumerable<OrderItem> items)
        {
            foreach (var item in items)
            {
                var inventory = await _queryRepository.Table<ProductInventory>()
                    .FirstOrDefaultAsync(x => x.VariantId == item.ProductVariantId)
                    ?? throw new InvalidOperationException(
                        _sharedlocalizer["InventoryNotFoundForProductVariant", item.ProductVariantId]);

                inventory.StockQuantity -= item.Quantity;
                inventory.ReservedQuantity -= item.Quantity;
                if (inventory.ReservedQuantity < 0) inventory.ReservedQuantity = 0;
                _commandRepository.Update(inventory);

                await _commandRepository.InsertAsync(new ProductInventoryTransaction
                {
                    ProductInventoryId = inventory.Id,
                    TransactionType = TransactionType.Sale,
                    StockQuantity = -item.Quantity,
                    ReservedQuantity = -item.Quantity,
                    CreatedDatetime = DateTime.UtcNow
                });
            }
        }

        /// <summary>
        /// Compensates <see cref="ApplyReservedStockAsSoldAsync"/> when credit capture fails
        /// (restore Stock ↑ and Reserved ↑ so the order can stay Pending).
        /// </summary>
        private async Task ReverseSoldStockToReservedAsync(IEnumerable<OrderItem> items)
        {
            foreach (var item in items)
            {
                var inventory = await _queryRepository.Table<ProductInventory>()
                    .FirstOrDefaultAsync(x => x.VariantId == item.ProductVariantId);
                if (inventory == null) continue;

                inventory.StockQuantity += item.Quantity;
                inventory.ReservedQuantity += item.Quantity;
                _commandRepository.Update(inventory);

                await _commandRepository.InsertAsync(new ProductInventoryTransaction
                {
                    ProductInventoryId = inventory.Id,
                    TransactionType = TransactionType.Purchase,
                    StockQuantity = item.Quantity,
                    ReservedQuantity = item.Quantity,
                    CreatedDatetime = DateTime.UtcNow
                });
            }

            await _commandRepository.SaveChangesAsync();
        }

        /// <summary>
        /// Full store-credit (or zero-price) settlement.
        /// Order: stock convert (still Pending) → Capture credit → mark Paid.
        /// If Capture fails, stock is reversed so credit stays Reserved and the order stays unpaid.
        /// If Capture succeeded but Paid failed previously, retry skips stock (already converted) and only marks Paid.
        /// </summary>
        private async Task<Result<PreparePaymentModel>> FinalizeOrderPaidWithoutGatewayAsync(
            Ecommerce.Core.Domain.Order order)
        {
            var result = new Result<PreparePaymentModel>();

            var tracked = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                .Include(x => x.OrderItems)
                    .ThenInclude(i => i.ProductVariant)
                        .ThenInclude(v => v.Product)
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.Id == order.Id);

            if (tracked is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["OrderNotFound"];
                return result;
            }

            if (tracked.PaymentStatusId == PaymentStatus.Paid)
            {
                result.Data = new PreparePaymentModel { OrderId = tracked.Id };
                return result;
            }

            var alreadyCaptured = tracked.StoreCreditAmount > 0 &&
                await _queryRepository.Table<StoreCreditTransaction>()
                    .AnyAsync(x =>
                        x.OrderId == tracked.Id &&
                        x.TransactionType == StoreCreditTransactionType.Capture);

            // Retry after Capture succeeded but Paid did not: stock already converted — only mark Paid.
            if (!alreadyCaptured)
            {
                // 1) Convert reserved stock → sold while order is still Pending.
                using (var stockTxn = await _commandRepository.BeginTransactionAsync())
                {
                    try
                    {
                        await ApplyReservedStockAsSoldAsync(tracked.OrderItems);
                        await _commandRepository.SaveChangesAsync();
                        await stockTxn.CommitAsync();
                    }
                    catch (Exception ex)
                    {
                        await stockTxn.RollbackAsync();
                        result.Status = ResultStatusEnum.Failed;
                        result.Message = ex.Message;
                        result.Data = new PreparePaymentModel { OrderId = tracked.Id };
                        return result;
                    }
                }

                // 2) Capture wallet (credit still Reserved from CreateOrder).
                if (tracked.StoreCreditAmount > 0)
                {
                    var capture = await _creditService.CaptureForOrderAsync(tracked.UserId, tracked.Id);
                    if (!capture.Succeeded)
                    {
                        await ReverseSoldStockToReservedAsync(tracked.OrderItems);
                        result.Status = capture.Status;
                        result.Message = capture.Message;
                        result.Errors = capture.Errors;
                        result.Data = new PreparePaymentModel { OrderId = tracked.Id };
                        return result;
                    }
                }
            }

            // 3) Only after stock + credit are settled, mark Paid.
            tracked.OrderStatusId = OrderStatus.Processing;
            tracked.PaymentStatusId = PaymentStatus.Paid;
            _commandRepository.Update(tracked);
            await _commandRepository.SaveChangesAsync();

            order.OrderStatusId = tracked.OrderStatusId;
            order.PaymentStatusId = tracked.PaymentStatusId;

            result.Data = new PreparePaymentModel { OrderId = tracked.Id };

            var subject = _sharedlocalizer["AdminEmailPaidOrderSubject", tracked.Id].Value;
            await _adminNotificationService.NotifyAsync(AdminNotificationEvent.PaidOrder, subject, [
                (_sharedlocalizer["AdminLabelOrderId"].Value, tracked.Id.ToString()),
                (_sharedlocalizer["AdminLabelCustomer"].Value, tracked.User?.Name ?? tracked.User?.Email ?? tracked.UserId.ToString()),
                (_sharedlocalizer["AdminLabelEmail"].Value, tracked.User?.Email ?? "-"),
                (_sharedlocalizer["AdminLabelFinalPrice"].Value, tracked.FinalPrice.ToString("N0")),
                (_sharedlocalizer["AdminLabelStoreCredit"].Value, tracked.StoreCreditAmount.ToString("N0")),
                (_sharedlocalizer["AdminLabelPayment"].Value, _sharedlocalizer["AdminLabelPaymentStoreCredit"].Value),
            ]);

            var customerPhone = !string.IsNullOrWhiteSpace(tracked.User?.PhoneNumber)
                ? tracked.User!.PhoneNumber
                : tracked.RecipientPhone;
            var lineItems = tracked.OrderItems.Select(i => (
                ProductName: string.IsNullOrWhiteSpace(i.ProductVariant?.Product?.Name)
                    ? $"Variant #{i.ProductVariantId}"
                    : i.ProductVariant!.Product!.Name,
                Quantity: i.Quantity,
                LineTotal: i.TotalPrice
            ));
            await _customerNotificationService.NotifyAsync(CustomerNotificationEvent.OrderPaid, new CustomerNotificationPayload
            {
                ToEmail = tracked.User?.Email,
                ToPhone = customerPhone,
                CustomerName = tracked.User?.Name,
                UserId = tracked.UserId,
                RelatedEntityType = "Order",
                RelatedEntityId = tracked.Id,
                OrderId = tracked.Id,
                FinalPrice = tracked.FinalPrice,
                Items = lineItems,
            });

            return result;
        }

        /// <summary>
        /// Creates a gateway payment for an already committed order and links it as the order's current payment.
        /// Gateway amount = FinalPrice − StoreCreditAmount. When gateway amount is 0, settles with store credit only (no redirect).
        /// </summary>
        private async Task<Result<PreparePaymentModel>> PreparePaymentForOrder(Ecommerce.Core.Domain.Order order)
        {
            var result = new Result<PreparePaymentModel>();
            try
            {
                var gatewayAmount = GetGatewayAmount(order);

                // A fully covered order still needs stock settlement, but has no gateway callback.
                if (gatewayAmount <= 0)
                {
                    return await FinalizeOrderPaidWithoutGatewayAsync(order);
                }

                if (order.PaymentMethodId == PaymentMethod.CashOnDelivery)
                {
                    result.Data = new PreparePaymentModel() { OrderId = order.Id };
                    return result;
                }

                var user = await _queryRepository.Table<User>()
                    .FirstOrDefaultAsync(a => a.Id == order.UserId);

                var paymentResult = await _paymentService.PreparePaymentAsync(
                    order.UserId,
                    gatewayAmount,
                    user?.PhoneNumber,
                    user?.Email,
                    order.PaymentProviderId,
                    PaymentPurpose.Order,
                    orderId: order.Id);

                if (!paymentResult.Succeeded)
                {
                    order.PaymentStatusId = PaymentStatus.Failed;
                    _commandRepository.Update(order);
                    await _commandRepository.SaveChangesAsync();

                    result.Message = paymentResult.Message;
                    result.Status = paymentResult.Status;
                    result.Errors = paymentResult.Errors;
                    result.Data = new PreparePaymentModel() { OrderId = order.Id };
                    return result;
                }

                order.PaymentId = paymentResult.Data.PaymentId;
                order.PaymentStatusId = PaymentStatus.Pending;
                _commandRepository.Update(order);
                await _commandRepository.SaveChangesAsync();

                return paymentResult;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Data = new PreparePaymentModel() { OrderId = order.Id };
                return result;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="transactionTrackingCode"></param>
        /// <param name="status"></param>
        /// <returns></returns>
        public async Task<Result<VerifyPaymentResultModel>> ConfirmOrder(int userId, ConfirmOrderRequest confirmOrderRequest)
        {
            var result = new Result<VerifyPaymentResultModel>();
            try
            {
                // Check ownership before any provider call that can capture funds.
                var verifyPayment = await _paymentService.VerifyPayment(confirmOrderRequest, userId: userId);

                if (verifyPayment.Data is null)
                {
                    result.Status = verifyPayment.Status;
                    result.Message = verifyPayment.Message;
                    result.Errors = verifyPayment.Errors;
                    result.Data = verifyPayment.Data;
                    return result;
                }

                if (verifyPayment.Data.OrderId is not int confirmedOrderId)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }

                var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                    .Include(x => x.OrderItems)
                        .ThenInclude(i => i.ProductVariant)
                            .ThenInclude(v => v.Product)
                    .Include(x => x.User)
                    .FirstOrDefaultAsync(x => x.Id == confirmedOrderId && x.UserId == userId);

                if (order is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }

                // already confirmed (callback called twice, or an old failed attempt is verified after a successful retry)
                if (order.PaymentStatusId == PaymentStatus.Paid)
                {
                    result.Data = verifyPayment.Data;
                    return result;
                }

                if (!verifyPayment.Succeeded)
                {
                    order.PaymentStatusId = PaymentStatus.Failed;
                    order.PaymentId = verifyPayment.Data.PaymentId;

                    _commandRepository.Update(order);
                    await _commandRepository.SaveChangesAsync();

                    result.Errors = verifyPayment.Errors;
                    result.Message = verifyPayment.Message;
                    result.Status = verifyPayment.Status;
                    result.Data = verifyPayment.Data;
                    return result;
                }

                // Mix / credit tender: Capture wallet BEFORE stock+Paid so a failed Capture
                // never leaves a Paid order with stuck Reserved credit. Capture is idempotent
                // so ConfirmOrder can be retried after a stock failure.
                if (order.StoreCreditAmount > 0)
                {
                    var capture = await _creditService.CaptureForOrderAsync(userId, order.Id);
                    if (!capture.Succeeded)
                    {
                        result.Status = capture.Status;
                        result.Message = capture.Message;
                        result.Errors = capture.Errors;
                        result.Data = verifyPayment.Data;
                        return result;
                    }
                }

                using var transaction = await _commandRepository.BeginTransactionAsync();
                try
                {
                    // Claim stock settlement once, in the same transaction as the inventory mutations.
                    if (order.PaymentProviderId == PaymentProvider.PayPal)
                    {
                        var changed = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                            .Where(o => o.Id == order.Id && o.PaymentId == verifyPayment.Data.PaymentId &&
                                o.OrderStatusId == OrderStatus.Pending && o.PaymentStatusId == PaymentStatus.Pending)
                            .ExecuteUpdateAsync(set => set.SetProperty(o => o.PaymentStatusId, PaymentStatus.Paid));
                        if (changed == 0)
                        {
                            await transaction.RollbackAsync();
                            return verifyPayment;
                        }
                    }
                    await ApplyReservedStockAsSoldAsync(order.OrderItems);

                    order.OrderStatusId = OrderStatus.Processing;
                    order.PaymentStatusId = PaymentStatus.Paid;
                    order.PaymentId = verifyPayment.Data.PaymentId;
                    _commandRepository.Update(order);

                    await _commandRepository.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (Exception stockEx)
                {
                    await transaction.RollbackAsync();
                    // Credit already captured (idempotent). Stock still reserved — retry ConfirmOrder
                    // will no-op Capture and retry stock + Paid.
                    result.Status = ResultStatusEnum.Failed;
                    result.Message = stockEx.Message;
                    result.Data = verifyPayment.Data;
                    return result;
                }

                result.Data = verifyPayment.Data;

                var subject = _sharedlocalizer["AdminEmailPaidOrderSubject", order.Id].Value;
                await _adminNotificationService.NotifyAsync(AdminNotificationEvent.PaidOrder, subject, [
                    (_sharedlocalizer["AdminLabelOrderId"].Value, order.Id.ToString()),
                    (_sharedlocalizer["AdminLabelCustomer"].Value, order.User?.Name ?? order.User?.Email ?? userId.ToString()),
                    (_sharedlocalizer["AdminLabelEmail"].Value, order.User?.Email ?? "-"),
                    (_sharedlocalizer["AdminLabelFinalPrice"].Value, order.FinalPrice.ToString(order.UserCurrencyType is CurrencyType.Dollar or CurrencyType.Euro ? "N2" : "N0")),
                    (_sharedlocalizer["AdminLabelPaymentId"].Value, order.PaymentId?.ToString() ?? "-"),
                ]);

                var customerPhone = !string.IsNullOrWhiteSpace(order.User?.PhoneNumber)
                    ? order.User!.PhoneNumber
                    : order.RecipientPhone;
                var lineItems = order.OrderItems.Select(i => (
                    ProductName: string.IsNullOrWhiteSpace(i.ProductVariant?.Product?.Name)
                        ? $"Variant #{i.ProductVariantId}"
                        : i.ProductVariant!.Product!.Name,
                    Quantity: i.Quantity,
                    LineTotal: i.TotalPrice
                ));
                await _customerNotificationService.NotifyAsync(CustomerNotificationEvent.OrderPaid, new CustomerNotificationPayload
                {
                    ToEmail = order.User?.Email,
                    ToPhone = customerPhone,
                    CustomerName = order.User?.Name,
                    UserId = order.UserId,
                    RelatedEntityType = "Order",
                    RelatedEntityId = order.Id,
                    OrderId = order.Id,
                    FinalPrice = order.FinalPrice,
                    Items = lineItems,
                });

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
        /// Void open attempts before cancelling an order or starting another attempt.
        /// </summary>
        private async Task VoidOpenAttemptsAsync(int orderId)
        {
            var attempts = _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                .Where(p => p.OrderId == orderId && !p.Deleted);
            // Voiding and claiming a PayPal capture both require Pending, so only one transition can win.
            await attempts.Where(p => p.Status == PaymentStatus.Pending)
                .ExecuteUpdateAsync(set => set.SetProperty(p => p.Status, PaymentStatus.Voided));
            if (await attempts.AnyAsync(p => p.Status == PaymentStatus.CapturePending || p.Status == PaymentStatus.Paid))
                throw new InvalidOperationException(_sharedlocalizer["PaymentReconciliationRequired"]);
        }

        public async Task<Result<PreparePaymentModel>> RetryPayment(int userId, int orderId)
        {
            var result = new Result<PreparePaymentModel>();
            try
            {
                var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                    .FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId && !x.Deleted);

                if (order is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }

                if (order.OrderStatusId == OrderStatus.Cancelled)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }

                // Already settled (full store credit or prior gateway success) — no redirect; client shows confirmation.
                if (order.PaymentStatusId == PaymentStatus.Paid)
                {
                    result.Data = new PreparePaymentModel { OrderId = order.Id };
                    return result;
                }

                // Reconcile an interrupted capture before allowing another payment attempt.
                if (order.PaymentProviderId == PaymentProvider.PayPal && order.PaymentId != null)
                {
                    var existing = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                        .AsNoTracking().SingleOrDefaultAsync(p => p.Id == order.PaymentId &&
                            p.OrderId == order.Id && !p.Deleted);
                    if (existing?.Status is PaymentStatus.CapturePending or PaymentStatus.Paid)
                    {
                        var confirmation = await ConfirmOrder(userId, new ConfirmOrderRequest
                        {
                            Authority = existing.TransactionTrackingCode!, Status = "OK"
                        });
                        result.Status = confirmation.Status;
                        result.Message = confirmation.Message;
                        if (confirmation.Succeeded) result.Data = new PreparePaymentModel { OrderId = order.Id };
                        return result;
                    }
                }

                var hasSuccessfulPayment = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    .AnyAsync(x => x.OrderId == orderId && x.Status == PaymentStatus.Paid && !x.Deleted);

                if (hasSuccessfulPayment)
                {
                    order.PaymentStatusId = PaymentStatus.Paid;
                    if (order.OrderStatusId == OrderStatus.Pending)
                        order.OrderStatusId = OrderStatus.Processing;
                    _commandRepository.Update(order);
                    await _commandRepository.SaveChangesAsync();
                    result.Data = new PreparePaymentModel { OrderId = order.Id };
                    return result;
                }

                if (order.OrderStatusId != OrderStatus.Pending)
                {
                    result.Status = ResultStatusEnum.Failed;
                    result.Message = _sharedlocalizer["OnlyPendingUnpaidCanRetryPayment"];
                    return result;
                }

                if (order.PaymentStatusId != PaymentStatus.Pending &&
                    order.PaymentStatusId != PaymentStatus.Failed)
                {
                    result.Status = ResultStatusEnum.Failed;
                    result.Message = _sharedlocalizer["OnlyPendingUnpaidCanRetryPayment"];
                    return result;
                }

                // A replacement attempt must still use the original gateway and currency.
                if (order.PaymentMethodId != _gateway.Method || order.PaymentProviderId != _gateway.Provider || order.UserCurrencyType != _gateway.Settings.Unit)
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["OriginalGatewayUnavailable"];
                    return result;
                }

                var gatewayAmount = GetGatewayAmount(order);
                // Pending order fully covered by store credit — finalize without gateway.
                if (gatewayAmount <= 0)
                {
                    return await FinalizeOrderPaidWithoutGatewayAsync(order);
                }

                await VoidOpenAttemptsAsync(order.Id);

                var user = await _queryRepository.Table<User>()
                    .FirstOrDefaultAsync(a => a.Id == userId);

                if (user is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["UserNotFound"];
                    return result;
                }

                var paymentResult = await _paymentService.PreparePaymentAsync(
                    order.UserId,
                    gatewayAmount,
                    user.PhoneNumber,
                    user.Email,
                    order.PaymentProviderId,
                    PaymentPurpose.Order,
                    orderId: order.Id);

                if (!paymentResult.Succeeded)
                {
                    result.Message = paymentResult.Message;
                    result.Status = paymentResult.Status;
                    result.Errors = paymentResult.Errors;
                    return result;
                }

                order.PaymentStatusId = PaymentStatus.Pending;
                order.PaymentId = paymentResult.Data.PaymentId;
                _commandRepository.Update(order);
                await _commandRepository.SaveChangesAsync();

                return paymentResult;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        public async Task<Result> CancelOrder(int userId, int orderId)
        {
            var result = new Result();
            try
            {
                var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                    .Include(x => x.OrderItems)
                    .FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId);

                if (order is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }

                // Idempotent: already cancelled (e.g. auto-expired) — treat as success for the client.
                if (order.OrderStatusId == OrderStatus.Cancelled)
                {
                    return result;
                }

                if (order.OrderStatusId != OrderStatus.Pending)
                {
                    result.Status = ResultStatusEnum.Failed;
                    result.Message = _sharedlocalizer["OnlyPendingOrdersCanCancel"];
                    return result;
                }

                await CancelPendingOrderInternalAsync(order);
                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <inheritdoc />
        /// <remarks>
        /// Uses <see cref="CancelPendingOrderInternalAsync"/> which Releases wallet holds
        /// (StoreCreditAmount &gt; 0 → Reserve ledger) before cancelling — required for mix
        /// and credit-tender orders that never reached Capture/Paid.
        /// </remarks>
        public async Task<int> ExpireUnpaidPendingOrdersAsync()
        {
            var cutoff = DateTime.UtcNow.AddMinutes(-_orderPolicy.Current.UnpaidOrderExpiryMinutes);
            var expiredOrders = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                .Include(x => x.OrderItems)
                .Where(x =>
                    !x.Deleted &&
                    x.OrderStatusId == OrderStatus.Pending &&
                    (x.PaymentStatusId == PaymentStatus.Pending || x.PaymentStatusId == PaymentStatus.Failed) &&
                    x.CreatedOnUtc < cutoff)
                .ToListAsync();

            var expiredCount = 0;
            foreach (var order in expiredOrders)
            {
                try
                {
                    // Releases store credit (if reserved) + stock, then marks Cancelled.
                    await CancelPendingOrderInternalAsync(order);
                    expiredCount++;
                }
                catch
                {
                    // Continue with remaining orders; Hangfire will retry the job on the next schedule.
                    // Order stays Pending when wallet Release fails, so the next run can retry.
                }
            }

            return expiredCount;
        }

        /// <summary>
        /// Releases store-credit hold (if any), then reserved stock, voids pending payments,
        /// removes OrderDiscount, and marks the order Cancelled.
        ///
        /// Wallet order matters: Release runs BEFORE the cancel commit.
        /// ReleaseForOrderAsync is idempotent (skips if already Released/Captured/no Reserve).
        /// If Release fails, we throw while the order is still Pending so Hangfire expiry
        /// (and manual cancel retry) can try again — never leave Cancelled + stuck Reserved credit.
        /// If Release succeeds and the stock/cancel txn fails, credit is already back in Available;
        /// a later retry no-ops Release and finishes cancel/stock.
        /// </summary>
        private async Task CancelPendingOrderInternalAsync(Ecommerce.Core.Domain.Order order)
        {
            if (order.PaymentProviderId == PaymentProvider.PayPal)
                await VoidOpenAttemptsAsync(order.Id);

            // 1) Unlock wallet first (Available ← Reserved) while order is still Pending.
            if (order.StoreCreditAmount > 0)
            {
                var release = await _creditService.ReleaseForOrderAsync(order.UserId, order.Id);
                if (!release.Succeeded)
                {
                    throw new InvalidOperationException(
                        release.Message ?? $"Store credit release failed for order {order.Id}");
                }
            }

            // 2) Un-reserve inventory + void payments + mark Cancelled.
            using var transaction = await _commandRepository.BeginTransactionAsync();

            foreach (var item in order.OrderItems)
            {
                var inventory = await _queryRepository.Table<ProductInventory>()
                    .FirstOrDefaultAsync(x => x.VariantId == item.ProductVariantId);

                if (inventory != null)
                {
                    inventory.ReservedQuantity -= item.Quantity;
                    if (inventory.ReservedQuantity < 0) inventory.ReservedQuantity = 0;
                    _commandRepository.Update(inventory);

                    var inventoryTransaction = new ProductInventoryTransaction
                    {
                        ProductInventoryId = inventory.Id,
                        TransactionType = TransactionType.Purchase,
                        StockQuantity = inventory.StockQuantity,
                        ReservedQuantity = inventory.ReservedQuantity,
                        CreatedDatetime = DateTime.UtcNow
                    };
                    await _commandRepository.InsertAsync(inventoryTransaction);
                }
            }

            var orderDiscounts = await _queryRepository.Table<OrderDiscount>()
                .Where(x => x.OrderId == order.Id)
                .ToListAsync();
            if (orderDiscounts.Count > 0)
            {
                _commandRepository.Delete<OrderDiscount>(orderDiscounts);
            }

            var pendingPayments = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                .Where(x => x.OrderId == order.Id && !x.Deleted &&
                    (x.Status == PaymentStatus.Pending || x.Status == PaymentStatus.Failed))
                .ToListAsync();
            foreach (var payment in pendingPayments)
            {
                payment.Status = PaymentStatus.Voided;
                _commandRepository.Update(payment);
            }

            order.OrderStatusId = OrderStatus.Cancelled;
            if (order.PaymentStatusId == PaymentStatus.Pending || order.PaymentStatusId == PaymentStatus.Failed)
            {
                order.PaymentStatusId = PaymentStatus.Voided;
            }
            _commandRepository.Update(order);

            await _commandRepository.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        /// <inheritdoc />
        public async Task<Result<byte[]>> DownloadInvoice(int userId, int orderId)
        {
            return await BuildInvoicePdfAsync(orderId, userId);
        }

        /// <inheritdoc />
        public async Task<Result<byte[]>> DownloadAdminInvoice(int orderId)
        {
            return await BuildInvoicePdfAsync(orderId, userId: null);
        }

        private async Task<Result<byte[]>> BuildInvoicePdfAsync(int orderId, int? userId)
        {
            var result = new Result<byte[]>();
            try
            {
                var query = _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                    .Include(x => x.User)
                    .Include(x => x.OrderItems)
                        .ThenInclude(i => i.ProductVariant)
                            .ThenInclude(v => v.Product)
                    .Where(x => x.Id == orderId && !x.Deleted);

                if (userId.HasValue)
                {
                    query = query.Where(x => x.UserId == userId.Value);
                }

                var order = await query.FirstOrDefaultAsync();

                if (order is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    return result;
                }

                if (order.PaymentStatusId != PaymentStatus.Paid &&
                    order.PaymentStatusId != PaymentStatus.Authorized)
                {
                    result.Status = ResultStatusEnum.Failed;
                    result.Message = _sharedlocalizer["InvoiceOnlyForPaidOrders"];
                    return result;
                }

                var payment = order.PaymentId.HasValue
                    ? await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                        .FirstOrDefaultAsync(x => x.Id == order.PaymentId.Value && !x.Deleted)
                    : await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                        .Where(x => x.OrderId == orderId && !x.Deleted && x.Status == PaymentStatus.Paid)
                        .OrderByDescending(x => x.Id)
                        .FirstOrDefaultAsync();

                var shippingAmount = order.ShippingAmount;
                if (shippingAmount <= 0)
                {
                    var expectedWithoutShipping = order.TotalAmount - order.DiscountAmount;
                    var derived = order.FinalPrice - expectedWithoutShipping - order.GiftWrapAmount;
                    if (derived > 0) shippingAmount = derived;
                }

                var invoiceData = new OrderInvoiceData
                {
                    OrderId = order.Id,
                    CreatedOnUtc = order.CreatedOnUtc,
                    OrderStatus = order.OrderStatusId,
                    PaymentStatus = order.PaymentStatusId,
                    PaymentMethod = order.PaymentMethodId,
                    PaymentProvider = order.PaymentProviderId,
                    PaymentTrackingCode = payment?.PaymentTrackingCode ?? payment?.TransactionTrackingCode,
                    CustomerName = !string.IsNullOrWhiteSpace(order.RecipientName) ? order.RecipientName : order.User?.Name,
                    CustomerEmail = !string.IsNullOrWhiteSpace(order.RecipientEmail) ? order.RecipientEmail : order.User?.Email,
                    CustomerPhone = !string.IsNullOrWhiteSpace(order.RecipientPhone) ? order.RecipientPhone : order.User?.PhoneNumber,
                    AddressSnapshot = order.AddressSnapshot,
                    Currency = order.UserCurrencyType,
                    TotalAmount = order.TotalAmount,
                    DiscountAmount = order.DiscountAmount,
                    ShippingAmount = shippingAmount,
                    GiftWrap = order.GiftWrap,
                    GiftWrapAmount = order.GiftWrapAmount,
                    TaxAmount = order.TaxAmount,
                    FinalPrice = order.FinalPrice,
                    StoreCreditAmount = order.StoreCreditAmount,
                    LogoBytes = LoadBrandImage("clothshop.png"),
                    Items = order.OrderItems.Select(i => new OrderInvoiceLine
                    {
                        ProductName = string.IsNullOrWhiteSpace(i.ProductVariant?.Product?.Name)
                            ? $"Variant #{i.ProductVariantId}"
                            : $"{i.ProductVariant.Product.Name} ({i.ProductVariant.SKU})",
                        Quantity = i.Quantity,
                        UnitPrice = i.UnitPrice,
                        DiscountAmount = i.DiscountAmount,
                        TotalPrice = i.TotalPrice,
                    }).ToList()
                };

                result.Data = OrderInvoicePdfBuilder.Build(invoiceData, _sharedlocalizer, _shop.Current);
                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        private byte[]? LoadBrandImage(string fileName)
        {
            var candidates = new[]
            {
                Path.Combine(_hostEnvironment.ContentRootPath, "images", fileName),
                Path.Combine(AppContext.BaseDirectory, "images", fileName),
            };

            foreach (var path in candidates)
            {
                var bytes = TryReadImageBytes(path);
                if (bytes is { Length: > 0 })
                    return bytes;
            }

            return null;
        }

        private static byte[]? TryReadImageBytes(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllBytes(path) : null;
            }
            catch
            {
                return null;
            }
        }

        private static OrderAddressModel? MapAddress(Address? address)
        {
            if (address == null) return null;
            return new OrderAddressModel
            {
                CountryName = address.Country?.Name,
                StateProvinceName = address.StateProvince?.Name,
                City = address.City,
                Address1 = address.Address1,
                ZipPostalCode = address.ZipPostalCode,
                PhoneNumber = address.PhoneNumber
            };
        }

        private string FormatAddress(Address address, string? recipientName, string? recipientPhone, string? note)
        {
            var lines = new List<string>();

            var location = new List<string>();
            if (!string.IsNullOrWhiteSpace(address.Country?.Name)) location.Add(address.Country.Name.Trim());
            if (!string.IsNullOrWhiteSpace(address.StateProvince?.Name)) location.Add(address.StateProvince.Name.Trim());
            if (!string.IsNullOrWhiteSpace(address.City)) location.Add(address.City.Trim());
            if (!string.IsNullOrWhiteSpace(address.Address1)) location.Add(address.Address1.Trim());
            if (location.Count > 0) lines.Add(string.Join(", ", location));

            if (!string.IsNullOrWhiteSpace(address.ZipPostalCode))
                lines.Add($"{_sharedlocalizer["AddressZipCode"]}: {address.ZipPostalCode.Trim()}");

            if (!string.IsNullOrWhiteSpace(recipientName))
                lines.Add($"{_sharedlocalizer["AddressDeliverTo"]}: {recipientName.Trim()}");

            var phone = !string.IsNullOrWhiteSpace(recipientPhone)
                ? recipientPhone.Trim()
                : address.PhoneNumber?.Trim();
            if (!string.IsNullOrWhiteSpace(phone))
                lines.Add($"{_sharedlocalizer["AddressPhone"]}: {phone}");

            if (!string.IsNullOrWhiteSpace(note))
                lines.Add(note.Trim());

            return string.Join(Environment.NewLine, lines);
        }
    }
}