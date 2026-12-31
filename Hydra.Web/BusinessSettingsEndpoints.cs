using Hydra.Infrastructure.Notification.Verification;
using Hydra.Infrastructure.Notification.Email.Setting;
using Hydra.Infrastructure.Notification.Sms.Setting;
using Hydra.Common.Core.Constants;
using Hydra.Crm.Core.Domain.Subscribe;
using Hydra.Crm.Core.Interfaces.Settings;
using Hydra.Crm.Core.Models.Settings;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Infrastructure.Security.Extension;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Resources;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models.Settings;
using Hydra.Product.Core.Interfaces.Settings;
using Hydra.Product.Core.Models.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

internal static class BusinessSettingsEndpoints
{
    // Explicit registrations keep the generic editor away from credentials and arbitrary database keys.
    public static void MapBusinessSettings(this WebApplication app)
    {
        var notifications = app.MapGroup("/Setting/Notifications").RequireAuthorization()
            .RequirePermission(SettingPermissionTypes.SETTING_NOTIFICATION_MANAGEMENT);

        // Allow-list fields for all reads, including responses to save and reset.
        Register<SmtpOptions, ISmtpSettingService>(notifications, "/Smtp", credentials: new(
            x => new { x.IsEnabled, x.Server, x.Port, x.Security, x.Username },
            x => x.Password, (x, secret) => x.Password = secret,
            x => (x.Server, x.Port, x.Security, x.Username)));
        Register<ImapOptions, IImapSettingService>(notifications, "/Imap", credentials: new(
            x => new { x.IsEnabled, x.Server, x.Port, x.Security, x.Username },
            x => x.Password, (x, secret) => x.Password = secret,
            x => (x.Server, x.Port, x.Security, x.Username)));
        Register<SmsOptions, ISmsSettingService>(notifications, "/Sms", credentials: new(
            x => new { x.IsEnabled, x.AccountSid, x.FromNumber },
            x => x.AuthToken, (x, secret) => x.AuthToken = secret,
            x => x.AccountSid));

        var general = app.MapGroup("/Setting/General").RequireAuthorization()
            .RequirePermission(SettingPermissionTypes.SETTING_GENERAL_MANAGEMENT);
        var orders = app.MapGroup("/Setting/Order").RequireAuthorization()
            .RequirePermission(SettingPermissionTypes.SETTING_ORDER_MANAGEMENT);

        general.MapGet("/CurrencyImpact", CurrencyImpact.Read);
        general.MapGet("/Choices", (IQueryRepository db) => new Result<object> { Data = new
        {
            Countries = db.Table<Country>().Where(x => x.Published).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToList(),
            Labels = db.Table<SubscribeLabel>().OrderBy(x => x.Title).Select(x => new { x.Id, Name = x.Title }).ToList()
        } });
        Register<ShopOptions, IShopSettingService>(general, "/Shop", (value, db, _) =>
            value.Name?.Trim().Length is > 0 and <= 100 && db.Table<Country>().Any(x => x.Id == value.DefaultCountryId && x.Published));
        Register<ProductReviewOptions, IProductReviewSettingService>(general, "/Reviews");
        Register<SubscriptionOptions, ISubscriptionSettingService>(general, "/Subscription",
            (value, db, _) => db.Table<SubscribeLabel>().Any(x => x.Id == value.DefaultLabelId));
        Register<OrderPolicyOptions, IOrderPolicySettingService>(orders, "/Expiry");
        Register<AbandonedCartOptions, IAbandonedCartSettingService>(orders, "/Reminders");
        Register<GiftWrapOptions, IGiftWrapSettingService>(orders, "/Wrapping", (value, _, currency) =>
            value.Currency == currency && value.Amount is >= 0 and <= 99999999999999m &&
            decimal.Round(value.Amount, currency is "EUR" or "USD" ? 2 : 0) == value.Amount);

        app.MapGet("/Setting/Shop", (IShopSettingService service) =>
        {
            var shop = service.Current;
            return new Result<object> { Data = new { shop.Name, shop.Domain, shop.DefaultCurrency, CurrencyType = shop.Unit, shop.DefaultLanguage } };
        }).AllowAnonymous();
    }

    internal sealed record Change<T>(string Revision, T? Value, bool ClearSecret = false, string? Recipient = null, string? ConfirmCurrency = null);

    private sealed record Credentials<T>(Func<T, object> Project, Func<T, string> Secret,
        Action<T, string> Assign, Func<T, object> Identity);

    private static void Register<T, TService>(RouteGroupBuilder group, string path,
        Func<T, IQueryRepository, string, bool>? validate = null, Credentials<T>? credentials = null)
        where T : class where TService : class, IFeatureSettingService<T>
    {
        Result<object> Read(TService service, IShopSettingService shop)
        {
            var snapshot = service.Snapshot;
            if (credentials != null)
            {
                var value = snapshot.Value ?? service.Current;
                return new() { Data = new { Value = credentials.Project(value), snapshot.Revision,
                    HasSecret = !string.IsNullOrWhiteSpace(credentials.Secret(value)) } };
            }
            return new() { Data = new { snapshot.Value, snapshot.Revision, Currency = shop.Current.DefaultCurrency } };
        }

        // Saving and testing must enforce exactly the same credential binding.
        string? ResolveSecret(Change<T> input, TService service)
        {
            if (credentials != null && input.Value is { } value)
            {
                var snapshot = service.Snapshot;
                if (snapshot.Revision != input.Revision)
                    return "SettingChanged";
                if (input.ClearSecret) credentials.Assign(value, "");
                else if (string.IsNullOrWhiteSpace(credentials.Secret(value)) && snapshot.Value is { } old)
                {
                    // Never forward a stored password to a new destination.
                    if (!string.IsNullOrEmpty(credentials.Secret(old)) &&
                        !Equals(credentials.Identity(value), credentials.Identity(old)))
                        return "NotificationCredentialRequired";
                    credentials.Assign(value, credentials.Secret(old));
                }
            }
    
            return null;
        }

        if (credentials != null)
        {
            group.MapPost(path + "/Verify", async (Change<T> input, [FromServices] TService service,
                NotificationVerifier verifier, IStringLocalizer<SharedResource> text, CancellationToken token) =>
            {
                if (input.Value == null || input.ClearSecret)
                    return new Result { Status = ResultStatusEnum.InvalidValidation, Message = text["SettingInvalid"] };
                if (ResolveSecret(input, service) is { } error)
                    return new Result { Status = ResultStatusEnum.InvalidValidation, Message = text[error] };
                var result = await verifier.VerifyAsync(input.Value, input.Recipient, token);
                return new Result { Status = result.Success ? ResultStatusEnum.Succeeded : ResultStatusEnum.Failed,
                    Message = text[result.Key] };
            });
        }

        group.MapGet(path, ([FromServices] TService service, IShopSettingService shop) => Read(service, shop));
        foreach (var reset in new[] { false, true })
        {
            group.MapPost(reset ? path + "/Reset" : path, async (Change<T> input, [FromServices] TService service,
                IShopSettingService shop, IQueryRepository db, IStringLocalizer<SharedResource> text, CancellationToken token) =>
            {
                if (string.IsNullOrWhiteSpace(input.Revision) || !reset &&
                    (input.Value == null || validate?.Invoke(input.Value, db, shop.Current.DefaultCurrency) == false))
                    return new Result<object> { Status = ResultStatusEnum.InvalidValidation, Message = text["SettingInvalid"] };
                // Changing the unit, including through restore, requires an explicit target and current revision.
                if (typeof(T) == typeof(ShopOptions))
                {
                    var target = reset ? shop.ResetCurrency : ((ShopOptions)(object)input.Value!).DefaultCurrency;
                    if (target != shop.Current.DefaultCurrency && target != input.ConfirmCurrency)
                        return new Result<object> { Status = ResultStatusEnum.InvalidValidation, Message = text["CurrencyReviewRequired"] };
                }
                if (!reset && ResolveSecret(input, service) is { } error)
                    return new Result<object> { Status = ResultStatusEnum.InvalidValidation, Message = text[error] };
                var result = reset ? await service.ResetAsync(token, input.Revision)
                    : await service.SaveAsync(input.Value!, token, input.Revision);
                return result.Succeeded ? Read(service, shop)
                    : new Result<object> { Status = result.Status, Message = result.Message };
            });
        }
    }
}
