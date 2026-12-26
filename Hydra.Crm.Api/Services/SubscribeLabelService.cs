using Hydra.Crm.Core.Domain.Subscribe;
using Hydra.Crm.Core.Interfaces;
using Hydra.Crm.Core.Models.Subscribe;
using Hydra.Kernel.Extension;
using Hydra.Kernel.Interface;
using Hydra.Kernel.GeneralModels;
using Microsoft.EntityFrameworkCore;

using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Crm.Api.Services
{
    public class SubscribeLabelService : ISubscribeLabelService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;
        public SubscribeLabelService(IQueryRepository queryRepository, ICommandRepository commandRepository, IStringLocalizer<SharedResource> sharedlocalizer)
        {
            _sharedlocalizer = sharedlocalizer;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<SubscribeLabelModel>>> GetList(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<SubscribeLabelModel>>();

            var list = await (from subscribeLabel in _queryRepository.Table<SubscribeLabel>()
                              select new SubscribeLabelModel()
                              {
                                  Id = subscribeLabel.Id,
                                  Title = subscribeLabel.Title,
                                  InsertDate = subscribeLabel.InsertDate,
                              }).OrderByDescending(x => x.Id).ToPaginatedListAsync(dataGrid);

            result.Data = list;

            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public async Task<Result<List<SubscribeLabelModel>>> GetListForSelect()
        {
            var result = new Result<List<SubscribeLabelModel>>();

            var list = await _queryRepository.Table<SubscribeLabel>().Select(x => new SubscribeLabelModel()
            {
                Id = x.Id,
                Title = x.Title,
                InsertDate = x.InsertDate,
            }).ToListAsync();

            result.Data = list;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<SubscribeLabelModel>> GetById(int id)
        {
            var result = new Result<SubscribeLabelModel>();
            var subscribeLabel = await _queryRepository.Table<SubscribeLabel>().FirstAsync(x => x.Id == id);

            var subscribeLabelModel = new SubscribeLabelModel()
            {
                Id = subscribeLabel.Id,
                Title = subscribeLabel.Title,
                InsertDate = subscribeLabel.InsertDate
            };
            result.Data = subscribeLabelModel;

            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="subscribeLabelModel"></param>
        /// <returns></returns>
        public async Task<Result<SubscribeLabelModel>> Add(SubscribeLabelModel subscribeLabelModel)
        {
            var result = new Result<SubscribeLabelModel>();
            try
            {
                var isExist = await _queryRepository.Table<SubscribeLabel>().AnyAsync(x => x.Title == subscribeLabelModel.Title);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["TitleAlreadyExists"];
                    result.Errors.Add(new Error(nameof(subscribeLabelModel.Id), _sharedlocalizer["TitleAlreadyExists"]));
                    return result;
                }
                var subscribeLabel = new SubscribeLabel
                {
                    Title = subscribeLabelModel.Title,
                    InsertDate = DateTime.UtcNow
                };

                await _commandRepository.InsertAsync(subscribeLabel);
                await _commandRepository.SaveChangesAsync();

                subscribeLabelModel.Id = subscribeLabel.Id;

                result.Data = subscribeLabelModel;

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
        /// <param name="subscribeLabelModel"></param>
        /// <returns></returns>
        public async Task<Result<SubscribeLabelModel>> Update(SubscribeLabelModel subscribeLabelModel)
        {
            var result = new Result<SubscribeLabelModel>();
            try
            {
                var subscribeLabel = await _queryRepository.Table<SubscribeLabel>().FirstOrDefaultAsync(x => x.Id == subscribeLabelModel.Id);
                if (subscribeLabel is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["SubscribeLabelNotFound"];
                    return result;
                }
                var isExist = await _queryRepository.Table<SubscribeLabel>().AnyAsync(x => x.Id != subscribeLabelModel.Id && x.Title == subscribeLabelModel.Title);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["TitleAlreadyExists"];
                    result.Errors.Add(new Error(nameof(subscribeLabelModel.Id), _sharedlocalizer["TitleAlreadyExists"]));
                    return result;
                }

                subscribeLabel.Title = subscribeLabelModel.Title;
                _commandRepository.Update(subscribeLabel);

                await _commandRepository.SaveChangesAsync();

                result.Data = subscribeLabelModel;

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
            var subscribeLabel = await _queryRepository.Table<SubscribeLabel>().Include(x => x.Subscribes).FirstOrDefaultAsync(x => x.Id == id);
            if (subscribeLabel is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["SubscribeLabelNotFound"];
                return result;
            }

            if (subscribeLabel.Subscribes.Any())
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _sharedlocalizer["SubscribeLabelHasChildren"];
                return result;
            }
            _commandRepository.Delete(subscribeLabel);
            await _commandRepository.SaveChangesAsync();

            return result;
        }

    }
}