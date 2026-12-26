using Hydra.Auth.Domain;
using Hydra.Common.Core.Interfaces;
using Hydra.Common.Core.Models;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Kernel.Extension;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Microsoft.EntityFrameworkCore;
using MiniValidation;

using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Common.Api.Services
{
    public class AddressService : IAddressService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;
        private readonly ICustomerNotificationService _customerNotificationService;
        public AddressService(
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
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<List<AddressModel>>> GetUserAddresses(int userId)
        {
            var result = new Result<List<AddressModel>>();
            var userAddressModel = await _queryRepository.Table<Address>()
                .Include(x => x.Country)
                .ThenInclude(x => x.StateProvinces)
                .Where(x => x.UserId == userId).Select(address => new AddressModel()
                {
                    Id = address.Id,
                    UserId = address.UserId,
                    CountryId = address.CountryId,
                    CountryName = address.Country.Name,
                    StateProvinceId = address.StateProvinceId,
                    StateProvinceName = address.StateProvince.Name,
                    City = address.City,
                    County = address.County,
                    Title = address.Title,
                    PhoneNumber = address.PhoneNumber,
                    Address1 = address.Address1,
                    ZipPostalCode = address.ZipPostalCode,
                    GeoLocation = address.GeoLocation,
                    CreatedOnUtc = address.CreatedOnUtc,
                    IsDefault = address.IsDefault,
                }).ToListAsync();

            result.Data = userAddressModel;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<AddressModel>>> GetList(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<AddressModel>>();

            var list = await (from address in _queryRepository.Table<Address>()
                .Include(x => x.Country)
                .ThenInclude(x => x.StateProvinces)
                              select new AddressModel()
                              {
                                  Id = address.Id,
                                  UserId = address.UserId,
                                  CountryId = address.CountryId,
                                  CountryName = address.Country.Name,
                                  StateProvinceId = address.StateProvinceId,
                                  StateProvinceName = address.StateProvince.Name,
                                  City = address.City,
                                  County = address.County,
                                  Title = address.Title,
                                  PhoneNumber = address.PhoneNumber,
                                  Address1 = address.Address1,
                                  ZipPostalCode = address.ZipPostalCode,
                                  GeoLocation = address.GeoLocation,
                                  CreatedOnUtc = address.CreatedOnUtc,
                                  IsDefault = address.IsDefault,
                              }).OrderByDescending(x => x.Id).ToPaginatedListAsync(dataGrid);

            result.Data = list;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<AddressModel>> GetById(int id)
        {
            var result = new Result<AddressModel>();
            var address = await _queryRepository.Table<Address>()
                .Include(x => x.Country)
                .ThenInclude(x => x.StateProvinces)
                .FirstOrDefaultAsync(x => x.Id == id);

            var addressModel = new AddressModel()
            {
                Id = address.Id,
                UserId = address.UserId,
                CountryId = address.CountryId,
                CountryName = address.Country.Name,
                StateProvinceId = address.StateProvinceId,
                StateProvinceName = address.StateProvince.Name,
                City = address.City,
                County = address.County,
                Title = address.Title,
                PhoneNumber = address.PhoneNumber,
                Address1 = address.Address1,
                ZipPostalCode = address.ZipPostalCode,
                GeoLocation = address.GeoLocation,
                CreatedOnUtc = address.CreatedOnUtc,
                IsDefault = address.IsDefault,

            };
            result.Data = addressModel;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="addressModel"></param>
        /// <returns></returns>
        public async Task<Result<AddressModel>> Add(AddressModel addressModel)
        {
            var result = new Result<AddressModel>();
            try
            {
                if (!MiniValidator.TryValidate(addressModel, out _))
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = "One or more address fields exceed the maximum allowed length.";
                    return result;
                }

                bool isExist = await _queryRepository.Table<Address>().AsNoTracking().AnyAsync(x => x.Id == addressModel.Id);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["IdAlreadyExists"];
                    result.Errors.Add(new Error(nameof(addressModel.Id), _sharedlocalizer["IdAlreadyExists"]));
                    return result;
                }
                bool isTitleExist = await _queryRepository.Table<Address>().AsNoTracking().AnyAsync(x => x.UserId == addressModel.UserId && x.Title == addressModel.Title);
                if (isTitleExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["TitleAlreadyExists"];
                    result.Errors.Add(new Error(nameof(addressModel.Id), _sharedlocalizer["IdAlreadyExists"]));
                    return result;
                }

                var address = new Address()
                {
                    UserId = addressModel.UserId,
                    CountryId = addressModel.CountryId,
                    StateProvinceId = addressModel.StateProvinceId,
                    City = addressModel.City,
                    County = addressModel.County,
                    Title = addressModel.Title,
                    PhoneNumber = addressModel.PhoneNumber,
                    Address1 = addressModel.Address1,
                    ZipPostalCode = addressModel.ZipPostalCode,
                    GeoLocation = addressModel.GeoLocation,
                    CreatedOnUtc = addressModel.CreatedOnUtc,
                    IsDefault = false,
                };

                await _commandRepository.InsertAsync(address);
                await _commandRepository.SaveChangesAsync();
                var addressCount = _queryRepository.Table<Address>().AsNoTracking().Count(x => x.UserId == addressModel.UserId);
                // first address
                if (addressCount == 1 || addressModel.IsDefault)
                    await SetAsDefault(addressModel.UserId, address);

                addressModel.Id = address.Id;

                result.Data = addressModel;

                await NotifyAddressChangedAsync(CustomerNotificationEvent.AddressAdded, address);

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
        /// <param name="addressModel"></param>
        /// <returns></returns>
        public async Task<Result<AddressModel>> Update(AddressModel addressModel)
        {
            var result = new Result<AddressModel>();
            try
            {
                if (!MiniValidator.TryValidate(addressModel, out _))
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = "One or more address fields exceed the maximum allowed length.";
                    return result;
                }

                var address = await _queryRepository.Table<Address>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == addressModel.Id);
                if (address is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["AddressNotFound"];
                    return result;
                }
                bool isExist = await _queryRepository.Table<Address>()
                    .AnyAsync(x => x.UserId == addressModel.UserId && x.Id != addressModel.Id && x.Title == addressModel.Title);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["TitleAlreadyExists"];
                    result.Errors.Add(new Error(nameof(addressModel.Id), _sharedlocalizer["TitleAlreadyExists"]));
                    return result;
                }


                address.UserId = addressModel.UserId;
                address.CountryId = addressModel.CountryId;
                address.StateProvinceId = addressModel.StateProvinceId;
                address.City = addressModel.City;
                address.County = addressModel.County;
                address.Title = addressModel.Title;
                address.PhoneNumber = addressModel.PhoneNumber;
                address.Address1 = addressModel.Address1;
                address.ZipPostalCode = addressModel.ZipPostalCode;
                address.CreatedOnUtc = addressModel.CreatedOnUtc;
                address.GeoLocation = addressModel.GeoLocation;


                _commandRepository.Update(address);
                await _commandRepository.SaveChangesAsync();

                if (addressModel.IsDefault == true)
                    await SetAsDefault(addressModel.UserId, address);

                result.Data = addressModel;

                await NotifyAddressChangedAsync(CustomerNotificationEvent.AddressUpdated, address);

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        private async Task NotifyAddressChangedAsync(CustomerNotificationEvent eventType, Address address)
        {
            var user = await _queryRepository.Table<User>()
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == address.UserId);

            var toEmail = user?.Email;
            var toPhone = !string.IsNullOrWhiteSpace(user?.PhoneNumber)
                ? user!.PhoneNumber
                : address.PhoneNumber;
            var customerName = user?.Name;

            await _customerNotificationService.NotifyAsync(eventType, new CustomerNotificationPayload
            {
                ToEmail = toEmail,
                ToPhone = toPhone,
                CustomerName = customerName,
                UserId = address.UserId,
                RelatedEntityType = "Address",
                RelatedEntityId = address.Id,
            });
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="addressModel"></param>
        /// <returns></returns>
        private async Task<Result<bool>> SetAsDefault(int userId, Address address)
        {
            var result = new Result<bool>();
            try
            {
                var addresses = _queryRepository.Table<Address>().AsNoTracking().Where(x => x.UserId == userId && x.IsDefault == true && x.Id != address.Id).ToList();
                foreach (var item in addresses)
                {
                    item.IsDefault = false;
                    _commandRepository.Update(item);
                }
                await _commandRepository.SaveChangesAsync();

                address.IsDefault = true;

                _commandRepository.Update(address);
                await _commandRepository.SaveChangesAsync();

                result.Data = true;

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
        /// <param name="addressModel"></param>
        /// <returns></returns>
        public async Task<Result<bool>> SetAsDefault(int userId, int addressId)
        {
            var result = new Result<bool>();
            try
            {
                var address = await _queryRepository.Table<Address>().FirstAsync(x => x.Id == addressId);
                if (address is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["AddressNotFound"];
                    return result;
                }

                var addresses = _queryRepository.Table<Address>().AsNoTracking().Where(x => x.UserId == userId && x.IsDefault == true && x.Id != addressId).ToList();
                foreach (var item in addresses)
                {
                    item.IsDefault = false;
                    _commandRepository.Update(item);
                }
                await _commandRepository.SaveChangesAsync();

                address.IsDefault = true;

                _commandRepository.Update(address);
                await _commandRepository.SaveChangesAsync();

                result.Data = true;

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
            var address = await _queryRepository.Table<Address>().FirstOrDefaultAsync(x => x.Id == id);
            if (address is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["AddressNotFound"];
                return result;
            }
            var isDefault = address.IsDefault;
            var userId = address.UserId;
            _commandRepository.Delete(address);
            await _commandRepository.SaveChangesAsync();
            if (isDefault)
            {
                var firstAddress = _queryRepository.Table<Address>().FirstOrDefault(x => x.UserId == userId);
                if (firstAddress != null)
                    await SetAsDefault(userId, firstAddress);

            }
            return result;
        }
    }
}