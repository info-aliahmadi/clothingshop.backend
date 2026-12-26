using System.Text.Json;
using Hydra.Crm.Core.Interfaces;
using Hydra.Crm.Core.Models.Push;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WebPush;
using PushSubEntity = Hydra.Crm.Core.Domain.Push.PushSubscription;

using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Crm.Api.Services
{
    public class PushSubscriptionService : IPushSubscriptionService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PushSubscriptionService> _logger;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;

        public PushSubscriptionService(IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IConfiguration configuration,
            ILogger<PushSubscriptionService> logger,
            IStringLocalizer<SharedResource> sharedlocalizer)
        {
            _sharedlocalizer = sharedlocalizer;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _configuration = configuration;
            _logger = logger;
        }

        public string? GetPublicVapidKey()
        {
            var key = _configuration["WebPush:PublicKey"];
            return string.IsNullOrWhiteSpace(key) ? null : key;
        }

        public async Task<Result<bool>> SubscribeAsync(int userId, PushSubscriptionModel model)
        {
            var result = new Result<bool>();
            try
            {
                if (string.IsNullOrWhiteSpace(model.Endpoint) ||
                    string.IsNullOrWhiteSpace(model.P256dh) ||
                    string.IsNullOrWhiteSpace(model.Auth))
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = _sharedlocalizer["InvalidPushSubscription"];
                    return result;
                }

                var existing = await _queryRepository.Table<PushSubEntity>()
                    .FirstOrDefaultAsync(x => x.Endpoint == model.Endpoint);

                if (existing != null)
                {
                    existing.UserId = userId;
                    existing.P256dh = model.P256dh;
                    existing.Auth = model.Auth;
                    existing.Client = model.Client;
                    existing.LastUsedOnUtc = DateTime.UtcNow;
                    _commandRepository.Update(existing);
                }
                else
                {
                    await _commandRepository.InsertAsync(new PushSubEntity
                    {
                        UserId = userId,
                        Endpoint = model.Endpoint.Trim(),
                        P256dh = model.P256dh.Trim(),
                        Auth = model.Auth.Trim(),
                        Client = model.Client,
                        CreatedOnUtc = DateTime.UtcNow,
                        LastUsedOnUtc = DateTime.UtcNow,
                    });
                }

                await _commandRepository.SaveChangesAsync();
                result.Data = true;
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save push subscription for user {UserId}", userId);
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = ex.Message;
                return result;
            }
        }

        public async Task<Result<bool>> UnsubscribeAsync(int userId, string endpoint)
        {
            var result = new Result<bool>();
            try
            {
                var existing = await _queryRepository.Table<PushSubEntity>()
                    .FirstOrDefaultAsync(x => x.UserId == userId && x.Endpoint == endpoint);

                if (existing != null)
                {
                    _commandRepository.Delete(existing);
                    await _commandRepository.SaveChangesAsync();
                }

                result.Data = true;
                return result;
            }
            catch (Exception ex)
            {
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = ex.Message;
                return result;
            }
        }

        public async Task NotifyUsersAsync(IEnumerable<int> userIds, string title, string body, string? url = null)
        {
            var ids = userIds.Where(id => id > 0).Distinct().ToArray();
            if (ids.Length == 0) return;

            var publicKey = _configuration["WebPush:PublicKey"];
            var privateKey = _configuration["WebPush:PrivateKey"];
            var subject = _configuration["WebPush:Subject"] ?? "mailto:info@kidytoy.com";

            if (string.IsNullOrWhiteSpace(publicKey) || string.IsNullOrWhiteSpace(privateKey))
            {
                _logger.LogWarning("WebPush VAPID keys are not configured");
                return;
            }

            var subscriptions = await _queryRepository.Table<PushSubEntity>()
                .AsNoTracking()
                .Where(x => ids.Contains(x.UserId))
                .ToListAsync();

            if (subscriptions.Count == 0) return;

            var client = new WebPushClient();
            var vapid = new VapidDetails(subject, publicKey, privateKey);
            var payload = JsonSerializer.Serialize(new
            {
                title,
                body,
                url = url ?? "/",
            });

            foreach (var sub in subscriptions)
            {
                try
                {
                    var webPushSub = new WebPush.PushSubscription(sub.Endpoint, sub.P256dh, sub.Auth);
                    await client.SendNotificationAsync(webPushSub, payload, vapid);
                }
                catch (WebPushException ex) when ((int)ex.StatusCode is 404 or 410)
                {
                    try
                    {
                        var stale = await _queryRepository.Table<PushSubEntity>()
                            .FirstOrDefaultAsync(x => x.Id == sub.Id);
                        if (stale != null)
                        {
                            _commandRepository.Delete(stale);
                            await _commandRepository.SaveChangesAsync();
                        }
                    }
                    catch (Exception deleteEx)
                    {
                        _logger.LogWarning(deleteEx, "Failed to remove stale push subscription {Id}", sub.Id);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send push to subscription {Id}", sub.Id);
                }
            }
        }
    }
}
