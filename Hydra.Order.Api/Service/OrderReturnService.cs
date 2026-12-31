using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Resources;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Models.Return;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Hydra.Order.Api.Services
{
    public class OrderReturnService : IOrderReturnService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly ICreditService _creditService;
        private readonly IAdminNotificationService _adminNotificationService;
        private readonly ICustomerNotificationService _customerNotificationService;
        private readonly IStringLocalizer<SharedResource> _localizer;

        public OrderReturnService(
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            ICreditService creditService,
            IAdminNotificationService adminNotificationService,
            ICustomerNotificationService customerNotificationService,
            IStringLocalizer<SharedResource> localizer)
        {
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _creditService = creditService;
            _adminNotificationService = adminNotificationService;
            _customerNotificationService = customerNotificationService;
            _localizer = localizer;
        }

        public async Task<Result<OrderReturnRequestModel>> CreateAsync(int userId, CreateOrderReturnRequest request)
        {
            var result = new Result<OrderReturnRequestModel>();

            if (request.OrderId <= 0 || request.Items is null || request.Items.Count == 0)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["OrderReturnItemsRequired"];
                return result;
            }

            var reason = (request.Reason ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["OrderReturnReasonRequired"];
                return result;
            }

            var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.ProductVariant)
                        .ThenInclude(v => v!.Product)
                .FirstOrDefaultAsync(o => o.Id == request.OrderId && o.UserId == userId && !o.Deleted);

            if (order is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["OrderNotFound"];
                return result;
            }

            if (!IsReturnEligible(order))
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["OrderReturnNotEligible"];
                return result;
            }

            var remainingByItem = await GetRemainingReturnableQtyAsync(order.Id, order.OrderItems);
            var normalized = new List<(OrderItem item, int qty)>();
            foreach (var line in request.Items)
            {
                if (line.Quantity <= 0) continue;
                var orderItem = order.OrderItems.FirstOrDefault(i => i.Id == line.OrderItemId);
                if (orderItem is null)
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _localizer["OrderReturnItemInvalid"];
                    return result;
                }

                if (!remainingByItem.TryGetValue(orderItem.Id, out var remaining) || line.Quantity > remaining)
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _localizer["OrderReturnQtyExceeded"];
                    return result;
                }

                normalized.Add((orderItem, line.Quantity));
            }

            if (normalized.Count == 0)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["OrderReturnItemsRequired"];
                return result;
            }

            var hasPending = await _queryRepository.Table<OrderReturnRequest>()
                .AnyAsync(r =>
                    r.OrderId == order.Id &&
                    r.Status == OrderReturnStatus.Requested);
            if (hasPending)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["OrderReturnPendingExists"];
                return result;
            }

            var (lineAmounts, shippingAdd, wrapAdd) = ComputeRefundParts(order, normalized, remainingByItem);
            var requestedAmount = RoundMoney(
                lineAmounts.Sum(x => x.unitRefund * x.qty) + shippingAdd + wrapAdd);
            var remainingCap = RoundMoney(Math.Max(0, order.FinalPrice - order.RefundedAmount));
            if (requestedAmount > remainingCap)
                requestedAmount = remainingCap;

            if (requestedAmount <= 0)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["OrderReturnNothingToRefund"];
                return result;
            }

            var entity = new OrderReturnRequest
            {
                OrderId = order.Id,
                UserId = userId,
                Status = OrderReturnStatus.Requested,
                Reason = reason,
                CustomerNote = string.IsNullOrWhiteSpace(request.CustomerNote)
                    ? null
                    : request.CustomerNote.Trim(),
                RequestedAmount = requestedAmount,
                ApprovedAmount = 0,
                CreatedOnUtc = DateTime.UtcNow,
                Items = lineAmounts.Select(x => new OrderReturnItem
                {
                    OrderItemId = x.item.Id,
                    Quantity = x.qty,
                    UnitRefundAmount = x.unitRefund,
                }).ToList(),
            };

            await _commandRepository.InsertAsync(entity);
            await _commandRepository.SaveChangesAsync();

            await NotifyReturnRequestedAsync(userId, entity);

            result.Data = await MapByIdAsync(entity.Id);
            return result;
        }

        public async Task<Result<List<OrderReturnRequestModel>>> GetMyListAsync(int userId, int take = 50)
        {
            var result = new Result<List<OrderReturnRequestModel>>();
            take = Math.Clamp(take, 1, 100);
            var ids = await _queryRepository.Table<OrderReturnRequest>()
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedOnUtc)
                .Take(take)
                .Select(r => r.Id)
                .ToListAsync();

            var list = new List<OrderReturnRequestModel>();
            foreach (var id in ids)
            {
                var model = await MapByIdAsync(id);
                if (model is not null) list.Add(model);
            }

            result.Data = list;
            return result;
        }

        public async Task<Result<OrderReturnRequestModel>> GetMyByIdAsync(int userId, int returnId)
        {
            var result = new Result<OrderReturnRequestModel>();
            var owns = await _queryRepository.Table<OrderReturnRequest>()
                .AnyAsync(r => r.Id == returnId && r.UserId == userId);
            if (!owns)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["OrderReturnNotFound"];
                return result;
            }

            result.Data = await MapByIdAsync(returnId);
            return result;
        }

        public async Task<Result<PaginatedList<OrderReturnRequestModel>>> GetAdminListAsync(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<OrderReturnRequestModel>>();

            var page = await (
                from r in _queryRepository.Table<OrderReturnRequest>()
                join user in _queryRepository.Table<User>() on r.UserId equals user.Id
                select new OrderReturnRequestModel
                {
                    Id = r.Id,
                    OrderId = r.OrderId,
                    CurrencyType = r.Order.UserCurrencyType,
                    UserId = r.UserId,
                    UserName = user.Name,
                    UserEmail = user.Email,
                    UserAvatar = user.Avatar,
                    Status = r.Status,
                    Reason = r.Reason,
                    CustomerNote = r.CustomerNote,
                    AdminNote = r.AdminNote,
                    RequestedAmount = r.RequestedAmount,
                    ApprovedAmount = r.ApprovedAmount,
                    CreatedOnUtc = r.CreatedOnUtc,
                    ProcessedOnUtc = r.ProcessedOnUtc,
                })
                .OrderByDescending(x => x.Id)
                .ToPaginatedListAsync(dataGrid, new[]
                {
                    "UserName",
                    "UserEmail",
                    "Reason",
                });

            // Items loaded for current page
            var ids = page.Items.Select(x => x.Id).ToList();
            if (ids.Count > 0)
            {
                var itemRows = await (
                    from i in _queryRepository.Table<OrderReturnItem>()
                    where ids.Contains(i.OrderReturnRequestId)
                    join oi in _queryRepository.Table<OrderItem>() on i.OrderItemId equals oi.Id
                    join v in _queryRepository.Table<ProductVariant>() on oi.ProductVariantId equals v.Id
                    join p in _queryRepository.Table<Ecommerce.Core.Domain.Product>() on v.ProductId equals p.Id
                    select new
                    {
                        i.OrderReturnRequestId,
                        i.Id,
                        i.OrderItemId,
                        oi.ProductVariantId,
                        ProductName = p.Name,
                        ImagePreview = p.ImagePreview,
                        i.Quantity,
                        i.UnitRefundAmount,
                    }).ToListAsync();

                foreach (var row in page.Items)
                {
                    row.Items = itemRows
                        .Where(x => x.OrderReturnRequestId == row.Id)
                        .Select(x => new OrderReturnItemModel
                        {
                            Id = x.Id,
                            OrderItemId = x.OrderItemId,
                            ProductVariantId = x.ProductVariantId,
                            ProductName = x.ProductName,
                            ProductImagePreview = x.ImagePreview != null
                                ? new FileStorage.Core.Models.FileUploadModel(x.ImagePreview)
                                : null,
                            Quantity = x.Quantity,
                            UnitRefundAmount = x.UnitRefundAmount,
                        })
                        .ToList();
                }
            }

            result.Data = page;
            return result;
        }

        public async Task<Result<OrderReturnRequestModel>> GetAdminByIdAsync(int returnId)
        {
            var result = new Result<OrderReturnRequestModel>();
            var model = await MapByIdAsync(returnId);
            if (model is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["OrderReturnNotFound"];
                return result;
            }

            result.Data = model;
            return result;
        }

        public async Task<Result<OrderReturnRequestModel>> ApproveAsync(
            int adminUserId,
            ApproveOrderReturnRequest request)
        {
            var result = new Result<OrderReturnRequestModel>();
            var entity = await _queryRepository.Table<OrderReturnRequest>()
                .Include(r => r.Items)
                .FirstOrDefaultAsync(r => r.Id == request.ReturnId);

            if (entity is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["OrderReturnNotFound"];
                return result;
            }

            if (entity.Status != OrderReturnStatus.Requested)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["OrderReturnNotPending"];
                return result;
            }

            var order = await _queryRepository.Table<Ecommerce.Core.Domain.Order>()
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == entity.OrderId && !o.Deleted);

            if (order is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["OrderNotFound"];
                return result;
            }

            var approved = request.ApprovedAmount.HasValue
                ? RoundMoney(Math.Max(0, request.ApprovedAmount.Value))
                : entity.RequestedAmount;

            if (approved > entity.RequestedAmount)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _localizer["OrderReturnAmountTooHigh"];
                return result;
            }

            var remainingCap = RoundMoney(Math.Max(0, order.FinalPrice - order.RefundedAmount));
            if (approved > remainingCap)
                approved = remainingCap;

            if (approved <= 0)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["OrderReturnNothingToRefund"];
                return result;
            }

            // Restock sold inventory for returned qty
            foreach (var item in entity.Items)
            {
                var orderItem = order.OrderItems.FirstOrDefault(i => i.Id == item.OrderItemId);
                if (orderItem is null) continue;
                await RestockSoldAsync(orderItem.ProductVariantId, item.Quantity);
            }

            var credit = await _creditService.CreditFromOrderReturnAsync(
                entity.UserId,
                entity.OrderId,
                entity.Id,
                approved);

            if (credit.Status != ResultStatusEnum.Succeeded)
            {
                result.Status = credit.Status;
                result.Message = credit.Message;
                return result;
            }

            order.RefundedAmount = RoundMoney(order.RefundedAmount + approved);
            if (order.RefundedAmount >= order.FinalPrice)
            {
                order.PaymentStatusId = PaymentStatus.Refunded;
                order.RefundedAmount = order.FinalPrice;
            }
            else if (order.RefundedAmount > 0)
            {
                order.PaymentStatusId = PaymentStatus.PartiallyRefunded;
            }

            _commandRepository.Update(order);

            if (order.PaymentId.HasValue)
            {
                var payment = await _queryRepository.Table<Ecommerce.Core.Domain.Payment>()
                    .FirstOrDefaultAsync(p => p.Id == order.PaymentId.Value && !p.Deleted);
                if (payment is not null)
                {
                    payment.Status = order.PaymentStatusId;
                    _commandRepository.Update(payment);
                }
            }

            entity.Status = OrderReturnStatus.Approved;
            entity.ApprovedAmount = approved;
            entity.AdminNote = string.IsNullOrWhiteSpace(request.AdminNote) ? null : request.AdminNote.Trim();
            entity.ProcessedOnUtc = DateTime.UtcNow;
            entity.ProcessedByUserId = adminUserId;
            _commandRepository.Update(entity);
            await _commandRepository.SaveChangesAsync();

            await NotifyReturnDecisionAsync(
                entity,
                adminUserId,
                CustomerNotificationEvent.OrderReturnApproved,
                entity.ApprovedAmount);

            result.Data = await MapByIdAsync(entity.Id);
            return result;
        }

        public async Task<Result<OrderReturnRequestModel>> RejectAsync(
            int adminUserId,
            RejectOrderReturnRequest request)
        {
            var result = new Result<OrderReturnRequestModel>();
            var entity = await _queryRepository.Table<OrderReturnRequest>()
                .FirstOrDefaultAsync(r => r.Id == request.ReturnId);

            if (entity is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _localizer["OrderReturnNotFound"];
                return result;
            }

            if (entity.Status != OrderReturnStatus.Requested)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = _localizer["OrderReturnNotPending"];
                return result;
            }

            entity.Status = OrderReturnStatus.Rejected;
            entity.AdminNote = string.IsNullOrWhiteSpace(request.AdminNote) ? null : request.AdminNote.Trim();
            entity.ProcessedOnUtc = DateTime.UtcNow;
            entity.ProcessedByUserId = adminUserId;
            _commandRepository.Update(entity);
            await _commandRepository.SaveChangesAsync();

            await NotifyReturnDecisionAsync(
                entity,
                adminUserId,
                CustomerNotificationEvent.OrderReturnRejected,
                entity.RequestedAmount);

            result.Data = await MapByIdAsync(entity.Id);
            return result;
        }

        private static bool IsReturnEligible(Ecommerce.Core.Domain.Order order)
        {
            if (order.OrderStatusId == OrderStatus.Cancelled)
                return false;

            return order.PaymentStatusId is PaymentStatus.Paid
                or PaymentStatus.Authorized
                or PaymentStatus.PartiallyRefunded;
        }

        private async Task<Dictionary<int, int>> GetRemainingReturnableQtyAsync(
            int orderId,
            ICollection<OrderItem> orderItems)
        {
            var approvedQty = await _queryRepository.Table<OrderReturnItem>()
                .Where(i =>
                    i.OrderReturnRequest.OrderId == orderId &&
                    i.OrderReturnRequest.Status == OrderReturnStatus.Approved)
                .GroupBy(i => i.OrderItemId)
                .Select(g => new { OrderItemId = g.Key, Qty = g.Sum(x => x.Quantity) })
                .ToListAsync();

            var map = orderItems.ToDictionary(i => i.Id, i => i.Quantity);
            foreach (var row in approvedQty)
            {
                if (map.ContainsKey(row.OrderItemId))
                    map[row.OrderItemId] = Math.Max(0, map[row.OrderItemId] - row.Qty);
            }

            return map;
        }

        /// <summary>
        /// Line refund = UnitPrice − (item DiscountAmount / Quantity) per unit.
        /// Shipping/wrap added only when this return finishes returning every line.
        /// </summary>
        private static (
            List<(OrderItem item, int qty, decimal unitRefund)> lineAmounts,
            decimal shippingAdd,
            decimal wrapAdd)
            ComputeRefundParts(
                Ecommerce.Core.Domain.Order order,
                List<(OrderItem item, int qty)> normalized,
                Dictionary<int, int> remainingBefore)
        {
            var lines = new List<(OrderItem item, int qty, decimal unitRefund)>();
            foreach (var (item, qty) in normalized)
            {
                var perUnitDiscount = item.Quantity > 0
                    ? RoundMoney(item.DiscountAmount / item.Quantity)
                    : 0m;
                var unitRefund = RoundMoney(Math.Max(0, item.UnitPrice - perUnitDiscount));
                lines.Add((item, qty, unitRefund));
            }

            var completesFullReturn = order.OrderItems.All(oi =>
            {
                remainingBefore.TryGetValue(oi.Id, out var rem);
                var returning = normalized.Where(n => n.item.Id == oi.Id).Sum(n => n.qty);
                return rem - returning <= 0;
            });

            decimal shippingAdd = 0;
            decimal wrapAdd = 0;
            if (completesFullReturn)
            {
                if (order.PayShippingNow && order.ShippingAmount > 0)
                    shippingAdd = RoundMoney(order.ShippingAmount);
                if (order.GiftWrapAmount > 0)
                    wrapAdd = RoundMoney(order.GiftWrapAmount);
            }

            return (lines, shippingAdd, wrapAdd);
        }

        private async Task RestockSoldAsync(int variantId, int quantity)
        {
            if (quantity <= 0) return;

            var inventory = await _queryRepository.Table<ProductInventory>()
                .FirstOrDefaultAsync(x => x.VariantId == variantId);
            if (inventory is null) return;

            inventory.StockQuantity += quantity;
            _commandRepository.Update(inventory);

            await _commandRepository.InsertAsync(new ProductInventoryTransaction
            {
                ProductInventoryId = inventory.Id,
                TransactionType = TransactionType.Return,
                StockQuantity = quantity,
                ReservedQuantity = 0,
                CreatedDatetime = DateTime.UtcNow,
            });
        }

        private async Task<OrderReturnRequestModel?> MapByIdAsync(int id)
        {
            var row = await (
                from r in _queryRepository.Table<OrderReturnRequest>()
                where r.Id == id
                join user in _queryRepository.Table<User>() on r.UserId equals user.Id
                select new OrderReturnRequestModel
                {
                    Id = r.Id,
                    OrderId = r.OrderId,
                    CurrencyType = r.Order.UserCurrencyType,
                    UserId = r.UserId,
                    UserName = user.Name,
                    UserEmail = user.Email,
                    UserAvatar = user.Avatar,
                    Status = r.Status,
                    Reason = r.Reason,
                    CustomerNote = r.CustomerNote,
                    AdminNote = r.AdminNote,
                    RequestedAmount = r.RequestedAmount,
                    ApprovedAmount = r.ApprovedAmount,
                    CreatedOnUtc = r.CreatedOnUtc,
                    ProcessedOnUtc = r.ProcessedOnUtc,
                }).FirstOrDefaultAsync();

            if (row is null) return null;

            var itemRows = await (
                from i in _queryRepository.Table<OrderReturnItem>()
                where i.OrderReturnRequestId == id
                join oi in _queryRepository.Table<OrderItem>() on i.OrderItemId equals oi.Id
                join v in _queryRepository.Table<ProductVariant>() on oi.ProductVariantId equals v.Id
                join p in _queryRepository.Table<Ecommerce.Core.Domain.Product>() on v.ProductId equals p.Id
                select new
                {
                    i.Id,
                    i.OrderItemId,
                    oi.ProductVariantId,
                    ProductName = p.Name,
                    ImagePreview = p.ImagePreview,
                    i.Quantity,
                    i.UnitRefundAmount,
                }).ToListAsync();

            row.Items = itemRows.Select(x => new OrderReturnItemModel
            {
                Id = x.Id,
                OrderItemId = x.OrderItemId,
                ProductVariantId = x.ProductVariantId,
                ProductName = x.ProductName,
                ProductImagePreview = x.ImagePreview != null
                    ? new FileStorage.Core.Models.FileUploadModel(x.ImagePreview)
                    : null,
                Quantity = x.Quantity,
                UnitRefundAmount = x.UnitRefundAmount,
            }).ToList();

            return row;
        }

        private async Task NotifyReturnRequestedAsync(int userId, OrderReturnRequest entity)
        {
            var user = await _queryRepository.Table<User>()
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);
            var display = FormatUserDisplay(user, userId);

            await _adminNotificationService.NotifyAsync(
                AdminNotificationEvent.OrderReturnRequested,
                _localizer["AdminEmailOrderReturnRequestedSubject", entity.Id].Value,
                [
                    (_localizer["AdminLabelReturnId"].Value, entity.Id.ToString()),
                    (_localizer["AdminLabelOrderId"].Value, entity.OrderId.ToString()),
                    (_localizer["AdminLabelCustomer"].Value, display),
                    (_localizer["AdminLabelEmail"].Value, user?.Email ?? "-"),
                    (_localizer["AdminLabelAmount"].Value, entity.RequestedAmount.ToString("N0")),
                    (_localizer["AdminLabelReason"].Value, entity.Reason),
                ],
                actorUserId: userId,
                relatedUserId: userId,
                relatedEntityType: "OrderReturnRequest",
                relatedEntityId: entity.Id);

            await _customerNotificationService.NotifyAsync(
                CustomerNotificationEvent.OrderReturnRequested,
                new CustomerNotificationPayload
                {
                    ToEmail = user?.Email,
                    ToPhone = user?.PhoneNumber,
                    CustomerName = user?.Name,
                    UserId = userId,
                    ActorUserId = userId,
                    RelatedEntityType = "OrderReturnRequest",
                    RelatedEntityId = entity.Id,
                    OrderId = entity.OrderId,
                    FinalPrice = entity.RequestedAmount,
                });
        }

        private async Task NotifyReturnDecisionAsync(
            OrderReturnRequest entity,
            int adminUserId,
            CustomerNotificationEvent eventType,
            decimal amount)
        {
            var user = await _queryRepository.Table<User>()
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == entity.UserId);

            await _customerNotificationService.NotifyAsync(
                eventType,
                new CustomerNotificationPayload
                {
                    ToEmail = user?.Email,
                    ToPhone = user?.PhoneNumber,
                    CustomerName = user?.Name,
                    UserId = entity.UserId,
                    ActorUserId = adminUserId,
                    RelatedEntityType = "OrderReturnRequest",
                    RelatedEntityId = entity.Id,
                    OrderId = entity.OrderId,
                    FinalPrice = amount,
                    Note = entity.AdminNote,
                });
        }

        private static string FormatUserDisplay(User? user, int userId)
        {
            if (user is null) return $"User #{userId}";
            if (!string.IsNullOrWhiteSpace(user.Name)) return user.Name.Trim();
            if (!string.IsNullOrWhiteSpace(user.Email)) return user.Email.Trim();
            return $"User #{userId}";
        }

        private static decimal RoundMoney(decimal value) =>
            Math.Round(value, 0, MidpointRounding.AwayFromZero);
    }
}
