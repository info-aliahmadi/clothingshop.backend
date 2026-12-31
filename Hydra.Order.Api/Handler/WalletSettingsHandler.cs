using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Resources;
using Hydra.Order.Api.Services;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;

namespace Hydra.Order.Api.Handler;

// Each tab writes only its own revision. Gateway and SMTP readiness are read-only.
public static class WalletSettingsHandler
{
    public sealed record Change<T>(string Currency, string Revision, T Options);
    public sealed record ResetRequest(string Currency, string Revision, string Section);

    public static object Get(IWalletSettingService wallet, IGiftCardSettingService cards,
        CheckoutGateway gateway, HttpResponse response)
    {
        response.Headers.CacheControl = "no-store";
        var w = wallet.Snapshot;
        var c = cards.Snapshot;
        var unit = gateway.Settings.Unit;
        var defaults = new AmountOptions().Resolve(unit, true);
        return new Result<object> { Data = new
        {
            gateway.Settings.Currency, Online = gateway.Provider.HasValue, gateway.SmtpAvailable,
            Defaults = defaults, Wallet = w, GiftCard = c
        }};
    }

    private static Result Invalid(IStringLocalizer<SharedResource> text, string key = "SettingChanged") =>
        new() { Status = ResultStatusEnum.InvalidValidation, Message = text[key] };

    public static async Task<Result> SaveWallet(Change<WalletOptions> change, IWalletSettingService service,
        CheckoutGateway gateway, IStringLocalizer<SharedResource> text, CancellationToken token)
    {
        if (change.Currency != gateway.Settings.Currency || string.IsNullOrWhiteSpace(change.Revision))
            return Invalid(text);
        if (change.Options?.TopUp == null || change.Options.Withdrawal == null) return Invalid(text, "WalletLimitsInvalid");
        change.Options.Currency = gateway.Settings.Currency;
        return change.Options.IsValid() ? await service.SaveAsync(change.Options, token, change.Revision)
            : Invalid(text, "WalletLimitsInvalid");
    }

    public static async Task<Result> SaveCard(Change<GiftCardOptions> change, IGiftCardSettingService service,
        CheckoutGateway gateway, IStringLocalizer<SharedResource> text, CancellationToken token)
    {
        if (change.Currency != gateway.Settings.Currency || string.IsNullOrWhiteSpace(change.Revision))
            return Invalid(text);
        if (change.Options == null) return Invalid(text, "WalletLimitsInvalid");
        change.Options.Currency = gateway.Settings.Currency;
        return change.Options.IsValid() ? await service.SaveAsync(change.Options, token, change.Revision)
            : Invalid(text, "WalletLimitsInvalid");
    }

    public static async Task<Result> Reset(ResetRequest input, IWalletSettingService wallet, IGiftCardSettingService cards,
        CheckoutGateway gateway, IStringLocalizer<SharedResource> text, CancellationToken token)
    {
        if (input.Currency != gateway.Settings.Currency || string.IsNullOrWhiteSpace(input.Revision))
            return Invalid(text);
        return input.Section switch
        {
            "Wallet" => await wallet.ResetAsync(token, input.Revision),
            "GiftCard" => await cards.ResetAsync(token, input.Revision),
            _ => Invalid(text)
        };
    }
}
