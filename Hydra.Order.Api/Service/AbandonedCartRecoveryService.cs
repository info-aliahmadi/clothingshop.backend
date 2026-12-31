using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Kernel.Setting.Interface;
using System.Globalization;
using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Infrastructure.Notification.Models;
using Hydra.Kernel;
using Hydra.Kernel.Enums;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Localization;
using Hydra.Order.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderEntity = Hydra.Ecommerce.Core.Domain.Order;

namespace Hydra.Order.Api.Services
{
    public class AbandonedCartRecoveryService : IAbandonedCartRecoveryService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly ICustomerNotificationService _customerNotificationService;
        private readonly ILogger<AbandonedCartRecoveryService> _logger;

        private readonly IShopSettingService _shop;
        private readonly IAbandonedCartSettingService _abandonedCart;

        public AbandonedCartRecoveryService(
            IShopSettingService shop,
            IAbandonedCartSettingService abandonedCart,
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            ICustomerNotificationService customerNotificationService,
            ILogger<AbandonedCartRecoveryService> logger)
        {
            _shop = shop;
            _abandonedCart = abandonedCart;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _customerNotificationService = customerNotificationService;
            _logger = logger;
        }

        public async Task<int> ProcessAbandonedCartsAsync()
        {
            var policy = await _abandonedCart.GetAsync();
            if (!policy.Enabled || policy.MaximumReminders == 0) return 0;
            var now = DateTime.UtcNow;
            var delayCutoff = now.AddHours(-policy.DelayHours);
            var intervalCutoff = now.AddHours(-policy.ReminderIntervalHours);

            // Idle carts (ShoppingCart only — not wishlist), grouped by user.
            var abandonedCarts = await _queryRepository.Table<ShoppingCartItem>()
                .AsNoTracking()
                .Where(x => x.ShoppingCartTypeId == ShoppingCartTypeEnum.ShoppingCart)
                .GroupBy(x => x.UserId)
                .Select(g => new
                {
                    UserId = g.Key,
                    LastCartUpdatedOnUtc = g.Max(x => x.UpdatedOnUtc),
                    ItemCount = g.Sum(x => x.Quantity),
                })
                .Where(x => x.LastCartUpdatedOnUtc <= delayCutoff)
                .ToListAsync();

            if (abandonedCarts.Count == 0)
                return 0;

            var userIds = abandonedCarts.Select(x => x.UserId).ToList();

            var users = await _queryRepository.Table<User>()
                .AsNoTracking()
                .Where(u => userIds.Contains(u.Id))
                .Select(u => new { u.Id, u.Email, u.PhoneNumber, u.Name, u.DefaultLanguage })
                .ToDictionaryAsync(u => u.Id);

            var reminders = await _queryRepository.Table<AbandonedCartReminder>()
                .Where(r => userIds.Contains(r.UserId))
                .ToDictionaryAsync(r => r.UserId);

            // Users who placed an order at/after their last cart update already checked out
            // (cart may still hold items because CreateOrder does not clear the cart).
            var orderedUserIds = await _queryRepository.Table<OrderEntity>()
                .AsNoTracking()
                .Where(o => userIds.Contains(o.UserId) && o.OrderStatusId != OrderStatus.Cancelled)
                .Select(o => new { o.UserId, o.CreatedOnUtc })
                .ToListAsync();

            var latestOrderByUser = orderedUserIds
                .GroupBy(o => o.UserId)
                .ToDictionary(g => g.Key, g => g.Max(x => x.CreatedOnUtc));

            var notified = 0;

            foreach (var cart in abandonedCarts)
            {
                if (!users.TryGetValue(cart.UserId, out var user))
                    continue;

                if (string.IsNullOrWhiteSpace(user.Email) && string.IsNullOrWhiteSpace(user.PhoneNumber))
                    continue;

                if (latestOrderByUser.TryGetValue(cart.UserId, out var lastOrderAt)
                    && lastOrderAt >= cart.LastCartUpdatedOnUtc)
                {
                    continue;
                }

                reminders.TryGetValue(cart.UserId, out var reminder);

                var sameCartCycle = reminder != null
                    && ReminderMatchesCart(reminder.LastCartUpdatedOnUtc, cart.LastCartUpdatedOnUtc);

                if (sameCartCycle)
                {
                    if (reminder!.ReminderCount >= policy.MaximumReminders)
                        continue;

                    if (reminder.LastSentOnUtc > intervalCutoff)
                        continue;
                }

                var previousUiCulture = CultureInfo.CurrentUICulture;
                try
                {
                    CultureInfo.CurrentUICulture = CultureFor(user.DefaultLanguage);
                    await _customerNotificationService.NotifyAsync(
                        CustomerNotificationEvent.AbandonedCart,
                        new CustomerNotificationPayload
                        {
                            UserId = cart.UserId,
                            ToEmail = user.Email,
                            ToPhone = user.PhoneNumber,
                            CustomerName = user.Name,
                            CartItemCount = cart.ItemCount,
                            RelatedEntityType = nameof(ShoppingCartItem),
                            RelatedEntityId = cart.UserId,
                        });

                    var sentAt = DateTime.UtcNow;
                    if (reminder is null)
                    {
                        reminder = new AbandonedCartReminder
                        {
                            UserId = cart.UserId,
                            LastCartUpdatedOnUtc = cart.LastCartUpdatedOnUtc,
                            ReminderCount = 1,
                            LastSentOnUtc = sentAt,
                        };
                        await _commandRepository.InsertAsync(reminder);
                        reminders[cart.UserId] = reminder;
                    }
                    else if (sameCartCycle)
                    {
                        reminder.ReminderCount += 1;
                        reminder.LastSentOnUtc = sentAt;
                        _commandRepository.Update(reminder);
                    }
                    else
                    {
                        // Cart changed since last reminder — start a new cycle.
                        reminder.LastCartUpdatedOnUtc = cart.LastCartUpdatedOnUtc;
                        reminder.ReminderCount = 1;
                        reminder.LastSentOnUtc = sentAt;
                        _commandRepository.Update(reminder);
                    }

                    await _commandRepository.SaveChangesAsync();
                    notified++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed abandoned-cart recovery for user {UserId}", cart.UserId);
                }
                finally
                {
                    CultureInfo.CurrentUICulture = previousUiCulture;
                }
            }

            return notified;
        }

        /// <summary>
        /// Compare cart fingerprints with millisecond tolerance (timestamp precision).
        /// </summary>
        private static bool ReminderMatchesCart(DateTime reminderCartUpdated, DateTime cartUpdated)
            => Math.Abs((reminderCartUpdated - cartUpdated).TotalMilliseconds) < 1;

        private CultureInfo CultureFor(LanguageType? language)
        {
            var name = (language ?? _shop.Current.DefaultLanguage) switch
            {
                LanguageType.Arabic => CultureInfoTypes.ARABIC,
                LanguageType.English => "en",
                _ => CultureInfoTypes.FARSI,
            };
            return CultureInfo.GetCultureInfo(name);
        }
    }
}
