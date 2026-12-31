using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Resources;
using Hydra.Order.Api.Services;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models;
using Hydra.Order.Core.Models.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Hydra.Order.Api.Handler;

public static class PaymentSettingsHandler
{
    // Require an explicit null to turn off payments. An omitted selection is a malformed save.
    public sealed record Change(string Revision, string Currency,
        [property: System.Text.Json.Serialization.JsonRequired] string? Provider);
    public sealed record ResetRequest(string Revision, string Currency);
    public sealed record Model(string Revision, string Currency, string? Provider, string? ActiveProvider,
        bool OnlineEnabled, PaymentProviderStatus[] Providers);

    private static Result<Model> Read(IPaymentSettingService service, CheckoutSettings checkout,
        PaymentProviderCatalog catalog)
    {
        // Checkout options are captured at request start. Read the new revision after a save or reset.
        var snapshot = service.Snapshot;
        var selected = snapshot.Value?.Provider;
        var active = checkout.OnlineEnabled ? catalog.Resolve(selected, checkout.Unit) : null;
        return new() { Data = new(snapshot.Revision, checkout.Currency, selected, active?.ToString(),
            checkout.OnlineEnabled, catalog.Describe(checkout.Unit)) };
    }

    public static IResult Get(IPaymentSettingService service, IOptionsSnapshot<CheckoutSettings> checkout,
        PaymentProviderCatalog catalog, HttpResponse response)
    {
        response.Headers.CacheControl = "no-store";
        return Results.Ok(Read(service, checkout.Value, catalog));
    }

    public static Task<Result<Model>> Save(Change input, IPaymentSettingService service,
        IOptionsSnapshot<CheckoutSettings> checkout, PaymentProviderCatalog catalog,
        IStringLocalizer<SharedResource> text, CancellationToken token) =>
        Update(input, service, checkout.Value, catalog, text, false, token);

    public static Task<Result<Model>> Reset(ResetRequest input, IPaymentSettingService service,
        IOptionsSnapshot<CheckoutSettings> checkout, PaymentProviderCatalog catalog,
        IStringLocalizer<SharedResource> text, CancellationToken token) =>
        Update(new(input.Revision, input.Currency, null), service, checkout.Value, catalog, text, true, token);

    private static async Task<Result<Model>> Update(Change input, IPaymentSettingService service,
        CheckoutSettings checkout, PaymentProviderCatalog catalog, IStringLocalizer<SharedResource> text,
        bool reset, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(input.Revision) || input.Currency != checkout.Currency)
            return new() { Status = ResultStatusEnum.InvalidValidation, Message = text["SettingChanged"] };
        if (!reset && input.Provider != null && !checkout.OnlineEnabled)
            return new() { Status = ResultStatusEnum.InvalidValidation, Message = text["PaymentProviderUnavailable"] };

        var result = reset ? await service.ResetAsync(token, input.Revision)
            : await service.SaveAsync(new PaymentOptions { Provider = input.Provider }, token, input.Revision);
        return result.Succeeded ? Read(service, checkout, catalog)
            : new() { Status = result.Status, Message = result.Message };
    }
}
