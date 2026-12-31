using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Resources;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models;
using Hydra.Order.Core.Models.Settings;
using Hydra.Order.Core.Models.Shipping;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Hydra.Order.Api.Handler;

public static class ShippingSettingsHandler
{
    // Keep the dashboard's string labels and revision separate from stored options.
    private static ShippingSettingsModel Model(IShippingSettingService service, string currency)
    {
        var snapshot = service.Snapshot;
        var rate = snapshot.Value;
        if (rate == null || !rate.IsValid(currency))
            return new(currency, "", 0, null, nameof(ShippingPaymentMode.CustomerChoice), snapshot.Revision, false);
        return new(currency, rate.Policy.ToString(), rate.Cost, rate.FreeShippingThreshold,
            rate.PaymentMode.ToString(), snapshot.Revision, true);
    }

    public static IResult Get(IShippingSettingService service, IOptionsSnapshot<CheckoutSettings> checkout,
        HttpResponse response)
    {
        response.Headers.CacheControl = "no-store";
        return Results.Ok(new Result<ShippingSettingsModel> { Data = Model(service, checkout.Value.Currency) });
    }

    public sealed record ResetRequest(string Revision, string Currency);

    public static async Task<IResult> Reset(ResetRequest input, IShippingSettingService service,
        IOptionsSnapshot<CheckoutSettings> checkout, IStringLocalizer<SharedResource> text, CancellationToken token)
    {
        if (string.IsNullOrEmpty(input.Revision) || input.Currency != checkout.Value.Currency ||
            !(await service.ResetAsync(token, input.Revision)).Succeeded)
            return Results.Ok(new Result<ShippingSettingsModel> { Status = ResultStatusEnum.InvalidValidation,
                Message = text["ShippingSettingsChanged"] });
        return Results.Ok(new Result<ShippingSettingsModel> { Data = Model(service, input.Currency) });
    }

    public static async Task<IResult> Save(ShippingSettingsModel input, IShippingSettingService service,
        IOptionsSnapshot<CheckoutSettings> checkout, IStringLocalizer<SharedResource> text, CancellationToken token)
    {
        IResult Error(string name) => Results.Ok(new Result<ShippingSettingsModel>
        {
            Status = ResultStatusEnum.InvalidValidation, Message = text[name]
        });

        if (input.Currency != checkout.Value.Currency || string.IsNullOrEmpty(input.Revision))
            return Error("ShippingSettingsChanged");
        if (!Enum.TryParse<ShippingPolicy>(input.Policy, out var policy) || policy.ToString() != input.Policy ||
            !Enum.TryParse<ShippingPaymentMode>(input.PaymentMode, out var mode) || mode.ToString() != input.PaymentMode)
            return Error("InvalidShippingSettings");

        var rate = new ShippingOptions
        {
            Policy = policy, Cost = input.Cost, FreeShippingThreshold = input.FreeShippingThreshold,
            PaymentMode = policy == ShippingPolicy.Free ? ShippingPaymentMode.CustomerChoice : mode
        };
        if (!rate.IsValid(input.Currency)) return Error("InvalidShippingSettings");
        if (!(await service.SaveAsync(rate, token, input.Revision)).Succeeded) return Error("ShippingSettingsChanged");
        return Results.Ok(new Result<ShippingSettingsModel>
        {
            Data = Model(service, input.Currency), Message = text["ShippingSettingsSaved"]
        });
    }
}
