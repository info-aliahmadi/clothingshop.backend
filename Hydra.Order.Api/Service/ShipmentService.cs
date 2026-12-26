using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Models;
using Microsoft.EntityFrameworkCore;
using Hydra.Kernel.Extension;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;

using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Order.Api.Services
{
    public class ShipmentService : IShipmentService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;
        private readonly ICustomerNotificationService _customerNotificationService;
        public ShipmentService(
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IStringLocalizer<SharedResource> sharedlocalizer,
            ICustomerNotificationService customerNotificationService)
        {
            _sharedlocalizer = sharedlocalizer;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _customerNotificationService = customerNotificationService;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<ShipmentModel>>> GetList(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<ShipmentModel>>();

            var list = await (from shipment in _queryRepository.Table<Shipment>()
                              select new ShipmentModel()
                              {
                                  Id = shipment.Id,
                                  OrderId = shipment.OrderId,
                                  TrackingNumber = shipment.TrackingNumber,
                                  ShippingAddressSnapshot = shipment.ShippingAddressSnapshot,
                                  TotalWeight = shipment.TotalWeight,
                                  ShippedDateUtc = shipment.ShippedDateUtc,
                                  DeliveryDateUtc = shipment.DeliveryDateUtc,
                                  ReadyForPickupDateUtc = shipment.ReadyForPickupDateUtc,
                                  RecipientName = shipment.RecipientName,
                                  PhoneNumber = shipment.PhoneNumber,
                                  Email = shipment.Email,
                                  AdminComment = shipment.AdminComment,
                                  CreatedOnUtc = shipment.CreatedOnUtc,
                                  //ShipmentItems = shipment.ShipmentItems,

                              }).OrderByDescending(x => x.Id).ToPaginatedListAsync(dataGrid);

            result.Data = list;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<ShipmentModel>> GetById(int id)
        {
            var result = new Result<ShipmentModel>();
            var shipment = await _queryRepository.Table<Shipment>().FirstOrDefaultAsync(x => x.Id == id);

            var shipmentModel = new ShipmentModel()
            {
                Id = shipment.Id,
                OrderId = shipment.OrderId,
                TrackingNumber = shipment.TrackingNumber,
                ShippingAddressSnapshot = shipment.ShippingAddressSnapshot,
                TotalWeight = shipment.TotalWeight,
                ShippedDateUtc = shipment.ShippedDateUtc,
                DeliveryDateUtc = shipment.DeliveryDateUtc,
                ReadyForPickupDateUtc = shipment.ReadyForPickupDateUtc,
                RecipientName = shipment.RecipientName,
                PhoneNumber = shipment.PhoneNumber,
                Email = shipment.Email,
                AdminComment = shipment.AdminComment,
                CreatedOnUtc = shipment.CreatedOnUtc,
                //ShipmentItems = shipment.ShipmentItems,

            };
            result.Data = shipmentModel;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="shipmentModel"></param>
        /// <returns></returns>
        public async Task<Result<ShipmentModel>> Add(ShipmentModel shipmentModel)
        {
            var result = new Result<ShipmentModel>();
            try
            {
                bool isExist = await _queryRepository.Table<Shipment>().AnyAsync(x => x.Id == shipmentModel.Id);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["IdAlreadyExists"];
                    result.Errors.Add(new Error(nameof(shipmentModel.Id), _sharedlocalizer["IdAlreadyExists"]));
                    return result;
                }

                var dateNow = DateTime.UtcNow;

                var shipment = new Shipment()
                {
                    OrderId = shipmentModel.OrderId,
                    TrackingNumber = shipmentModel.TrackingNumber,
                    TotalWeight = shipmentModel.TotalWeight,
                    ShippedDateUtc = shipmentModel.ShippedDateUtc,
                    ReadyForPickupDateUtc = shipmentModel.ReadyForPickupDateUtc,
                    DeliveryDateUtc = shipmentModel.DeliveryDateUtc,
                    AdminComment = shipmentModel.AdminComment,
                    CreatedOnUtc = dateNow,
                };

                // Auto-populate contact info from Order if not provided by caller
                var order = await _queryRepository.Table<Hydra.Ecommerce.Core.Domain.Order>()
                    .Include(o => o.User)
                    .Include(o => o.Address)
                    .FirstOrDefaultAsync(o => o.Id == shipmentModel.OrderId);

                if (order is null)
                {
                    result.Message = _sharedlocalizer["OrderNotFound"];
                    result.Status = ResultStatusEnum.NotFound;
                    return result;
                }

                shipment.RecipientName = shipmentModel.RecipientName
                    ?? order.RecipientName
                    ?? order.User?.Name;
                shipment.PhoneNumber = shipmentModel.PhoneNumber
                    ?? order.RecipientPhone
                    ?? order.Address?.PhoneNumber;
                shipment.Email = shipmentModel.Email
                    ?? order.RecipientEmail
                    ?? order.User?.Email;
                shipment.ShippingAddressSnapshot = order.AddressSnapshot;

                await _commandRepository.InsertAsync(shipment);
                await _commandRepository.SaveChangesAsync();

                order.ShipmentId = shipment.Id;
                order.ShippingStatusId = Ecommerce.Core.Enums.ShippingStatus.Shipped;

                _commandRepository.Update(order);
                _commandRepository.SaveChanges();

                await NotifyOrderShippedAsync(shipment, order);

                shipmentModel.Id = shipment.Id;

                result.Data = shipmentModel;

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
        /// <param name="shipmentModel"></param>
        /// <returns></returns>
        public async Task<Result<ShipmentModel>> Update(ShipmentModel shipmentModel)
        {
            var result = new Result<ShipmentModel>();
            try
            {
                var shipment = await _queryRepository.Table<Shipment>().FirstAsync(x => x.Id == shipmentModel.Id);
                if (shipment is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["ShipmentNotFound"];
                    return result;
                }
                bool isExist = await _queryRepository.Table<Shipment>().AnyAsync(x => x.Id != shipmentModel.Id);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["IdAlreadyExists"];
                    result.Errors.Add(new Error(nameof(shipmentModel.Id), _sharedlocalizer["IdAlreadyExists"]));
                    return result;
                }

                var previousTrackingNumber = shipment.TrackingNumber;

                shipment.TrackingNumber = shipmentModel.TrackingNumber;
                shipment.TotalWeight = shipmentModel.TotalWeight;
                shipment.ShippedDateUtc = shipmentModel.ShippedDateUtc;
                shipment.DeliveryDateUtc = shipmentModel.DeliveryDateUtc;
                shipment.ReadyForPickupDateUtc = shipmentModel.ReadyForPickupDateUtc;
                shipment.AdminComment = shipmentModel.AdminComment;

                _commandRepository.Update(shipment);
                await _commandRepository.SaveChangesAsync();

                if (!string.IsNullOrWhiteSpace(shipment.TrackingNumber)
                    && !string.Equals(previousTrackingNumber, shipment.TrackingNumber, StringComparison.Ordinal))
                {
                    await NotifyOrderShippedAsync(shipment);
                }

                result.Data = shipmentModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        private async Task NotifyOrderShippedAsync(Shipment shipment, Hydra.Ecommerce.Core.Domain.Order? order = null)
        {
            if (string.IsNullOrWhiteSpace(shipment.TrackingNumber))
                return;

            order ??= await _queryRepository.Table<Hydra.Ecommerce.Core.Domain.Order>()
                .Include(o => o.User)
                .Include(o => o.Address)
                .FirstOrDefaultAsync(o => o.Id == shipment.OrderId);

            if (order is null)
                return;

            var toEmail = !string.IsNullOrWhiteSpace(shipment.Email)
                ? shipment.Email
                : !string.IsNullOrWhiteSpace(order.User?.Email)
                    ? order.User!.Email
                    : order.RecipientEmail;
            var toPhone = !string.IsNullOrWhiteSpace(shipment.PhoneNumber)
                ? shipment.PhoneNumber
                : !string.IsNullOrWhiteSpace(order.User?.PhoneNumber)
                    ? order.User!.PhoneNumber
                    : order.RecipientPhone;
            var customerName = !string.IsNullOrWhiteSpace(shipment.RecipientName)
                ? shipment.RecipientName
                : !string.IsNullOrWhiteSpace(order.User?.Name)
                    ? order.User!.Name
                    : order.RecipientName;

            await _customerNotificationService.NotifyAsync(CustomerNotificationEvent.OrderShipped, new CustomerNotificationPayload
            {
                ToEmail = toEmail,
                ToPhone = toPhone,
                CustomerName = customerName,
                UserId = order.UserId,
                RelatedEntityType = "Order",
                RelatedEntityId = order.Id,
                OrderId = order.Id,
                TrackingNumber = shipment.TrackingNumber,
            });
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result> Delete(int id)
        {
            var result = new Result();
            var shipment = await _queryRepository.Table<Shipment>().FirstOrDefaultAsync(x => x.Id == id);
            if (shipment is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ShipmentNotFound"];
                return result;
            }

            _commandRepository.Delete(shipment);
            await _commandRepository.SaveChangesAsync();

            return result;
        }

    }
}