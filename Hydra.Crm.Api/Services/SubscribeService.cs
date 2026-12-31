using Hydra.Crm.Core.Interfaces.Settings;
using System.Net;
using Hydra.Crm.Core.Domain.Subscribe;
using Hydra.Crm.Core.Interfaces;
using Hydra.Crm.Core.Models.Subscribe;
using Hydra.Infrastructure.Notification.Email.Interface;
using Hydra.Infrastructure.Notification.Email.Models;
using Hydra.Kernel;
using Hydra.Kernel.Extension;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MiniValidation;

namespace Hydra.Crm.Api.Services
{
    public class SubscribeService : ISubscribeService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<SubscribeService> _logger;

        private readonly ISubscriptionSettingService _subscriptions;

        public SubscribeService(
            ISubscriptionSettingService subscriptions,
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IStringLocalizer<SharedResource> sharedlocalizer,
            IEmailService emailService,
            IConfiguration configuration,
            ILogger<SubscribeService> logger)
        {
            _sharedlocalizer = sharedlocalizer;
            _subscriptions = subscriptions;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _emailService = emailService;
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="subscribeModel"></param>
        /// <returns></returns>
        public async Task<Result<UserSubscribeModel>> SubscribeUser(UserSubscribeModel subscribeUser)
        {
            var result = new Result<UserSubscribeModel>();
            try
            {
                // TryValidate returns true when valid; reject only when validation fails
                if (!MiniValidator.TryValidate(subscribeUser, out var errors))
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["EmailInvalid"];
                    result.Errors.Add(new Error(nameof(subscribeUser.Email), _sharedlocalizer["EmailInvalid"]));
                    return result;
                }

                var email = subscribeUser.Email.Trim().ToLowerInvariant();
                var isExist = await _queryRepository.Table<Subscribe>().AnyAsync(x => x.Email == email);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["EmailAlreadyExists"];
                    result.Errors.Add(new Error(nameof(subscribeUser.Email), _sharedlocalizer["EmailAlreadyExists"]));
                    return result;
                }

                var subscribe = new Subscribe()
                {
                    SubscribeLabelId = subscribeUser.SubscribeLabelId ?? _subscriptions.Current.DefaultLabelId,
                    Email = email,
                    InsertDate = DateTime.UtcNow
                };

                await _commandRepository.InsertAsync(subscribe);
                await _commandRepository.SaveChangesAsync();

                SendSubscribeConfirmationEmail(email);

                result.Data = subscribeUser;
                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        private void SendSubscribeConfirmationEmail(string email)
        {
            if (!_emailService.IsEnabled())
                return;

            try
            {
                var frontUrl = (_configuration["CoreOrigin:Url"] ?? "https://kidytoy.ir").TrimEnd('/');
                var brand = $"<strong>{WebUtility.HtmlEncode(_sharedlocalizer["InvoiceBrandName"])}</strong>";
                var subject = _sharedlocalizer["NewsletterSubscribeEmailSubject"].Value;
                var body = $"""
                    <p style="margin:0 0 14px;">{_sharedlocalizer["NewsletterSubscribeEmailGreeting"]}</p>
                    <p style="margin:0 0 14px;">{_sharedlocalizer["NewsletterSubscribeEmailBody1", brand]}</p>
                    <p style="margin:0 0 18px;">{_sharedlocalizer["NewsletterSubscribeEmailBody2"]}</p>
                    <p style="margin:0 0 24px;">
                      <a href="{frontUrl}" style="display:inline-block;padding:12px 22px;background:#6A5ACD;color:#FFFFFF;text-decoration:none;border-radius:10px;font-weight:600;">
                        {_sharedlocalizer["NewsletterSubscribeEmailCta"]}
                      </a>
                    </p>
                    """;

                var message = new EmailMessage
                {
                    Subject = subject,
                    Content = body,
                };
                message.ToAddresses.Add(new EmailAddress
                {
                    Address = email,
                    Name = email,
                });

                var sendResult = _emailService.Send(message);
                if (!sendResult.Succeeded)
                {
                    _logger.LogWarning(
                        "Newsletter subscribe email failed for {Email}: {Message}",
                        email,
                        sendResult.Message);
                }
            }
            catch (Exception ex)
            {
                // Subscription is already saved; email failure must not fail the API response
                _logger.LogError(ex, "Failed to send newsletter subscribe email to {Email}", email);
            }
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<SubscribeModel>>> GetList(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<SubscribeModel>>();

            var list = await (from subscribe in _queryRepository.Table<Subscribe>().Include(x => x.SubscribeLabel)
                              select new SubscribeModel()
                              {
                                  Id = subscribe.Id,
                                  Email = subscribe.Email,
                                  InsertDate = subscribe.InsertDate.ToShortDateString(),
                                  SubscribeLabelId = subscribe.SubscribeLabelId,
                                  SubscribeLabelTitle = subscribe.SubscribeLabel.Title,
                              }).OrderByDescending(x => x.Id).ToPaginatedListAsync(dataGrid);

            result.Data = list;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<SubscribeModel>> GetById(long id)
        {
            var result = new Result<SubscribeModel>();
            var subscribe = await _queryRepository.Table<Subscribe>().Include(x => x.SubscribeLabel).FirstAsync(x => x.Id == id);

            var subscribeModel = new SubscribeModel()
            {
                Id = subscribe.Id,
                Email = subscribe.Email,
                InsertDate = subscribe.InsertDate.ToShortDateString(),
                SubscribeLabelId = subscribe.SubscribeLabelId,
                SubscribeLabelTitle = subscribe.SubscribeLabel.Title,
            };
            result.Data = subscribeModel;

            return result;
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="subscribeModel"></param>
        /// <returns></returns>
        public async Task<Result<SubscribeModel>> Add(SubscribeModel subscribeModel)
        {
            var result = new Result<SubscribeModel>();
            try
            {
                var notExistLabelId = await _queryRepository.Table<SubscribeLabel>().AnyAsync(x => x.Id == subscribeModel.SubscribeLabelId);
                if (!notExistLabelId)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["SubscribeLabelNotFound"];
                    return result;
                }

                var isExist = await _queryRepository.Table<Subscribe>().AnyAsync(x => x.Email == subscribeModel.Email);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["EmailAlreadyExists"];
                    result.Errors.Add(new Error(nameof(subscribeModel.Email), _sharedlocalizer["EmailAlreadyExists"]));
                    return result;
                }
                var subscribe = new Subscribe()
                {
                    SubscribeLabelId = subscribeModel.SubscribeLabelId,
                    Email = subscribeModel.Email,
                    InsertDate = DateTime.UtcNow
                };

                await _commandRepository.InsertAsync(subscribe);
                await _commandRepository.SaveChangesAsync();

                subscribeModel.Id = subscribe.Id;

                result.Data = subscribeModel;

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
        /// <param name="subscribeModel"></param>
        /// <returns></returns>
        public async Task<Result<SubscribeModel>> Update(SubscribeModel subscribeModel)
        {
            var result = new Result<SubscribeModel>();
            try
            {
                var subscribe = await _queryRepository.Table<Subscribe>().FirstOrDefaultAsync(x => x.Id == subscribeModel.Id);
                if (subscribe is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["SubscribeNotFound"];
                    return result;
                }

                var notExistLabelId = await _queryRepository.Table<SubscribeLabel>().AnyAsync(x => x.Id == subscribeModel.SubscribeLabelId);
                if (!notExistLabelId)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["SubscribeLabelNotFound"];
                    return result;
                }

                var isExist = await _queryRepository.Table<Subscribe>().AnyAsync(x => x.Id != subscribeModel.Id && x.Email == subscribeModel.Email);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["EmailAlreadyExists"];
                    result.Errors.Add(new Error(nameof(subscribeModel.Email), _sharedlocalizer["EmailAlreadyExists"]));
                    return result;
                }

                subscribe.SubscribeLabelId = subscribeModel.SubscribeLabelId;
                subscribe.Email = subscribeModel.Email;

                _commandRepository.Update(subscribe);
                await _commandRepository.SaveChangesAsync();

                result.Data = subscribeModel;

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
        public async Task<Result> Delete(long id)
        {
            var result = new Result();
            var subscribe = await _queryRepository.Table<Subscribe>().FirstOrDefaultAsync(x => x.Id == id);
            if (subscribe is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["SubscribeNotFound"];
                return result;
            }

            _commandRepository.Delete(subscribe);
            await _commandRepository.SaveChangesAsync();

            return result;
        }

    }
}
