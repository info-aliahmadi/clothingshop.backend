using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Enums;
using Hydra.Order.Core.Interfaces;

namespace Hydra.Order.Core.Models.Paypal;

public sealed class PayPalOptions : IPaymentProviderOptions
{
    public PaymentProvider Provider => PaymentProvider.PayPal;
    public bool Supports(CurrencyType currency) => currency is CurrencyType.Dollar or CurrencyType.Euro;

    // Keep credentials restricted to the API host for the selected environment.
    public string BaseUrl => Mode == "Live"
        ? "https://api-m.paypal.com/"
        : "https://api-m.sandbox.paypal.com/";

    public string Mode { get; set; } = "Sandbox";
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";
    public string CallbackUrl { get; set; } = "";

    // The return page appends its own query parameters. Only local sandbox callbacks may use HTTP.
    public bool Configured => Mode is "Live" or "Sandbox" &&
        !string.IsNullOrWhiteSpace(ClientId) && !ClientId.Contains(':') && !string.IsNullOrWhiteSpace(ClientSecret) &&
        Uri.TryCreate(CallbackUrl, UriKind.Absolute, out var url) &&
        (url.Scheme == "https" || (Mode == "Sandbox" && url.IsLoopback && url.Scheme == "http")) &&
        url.Query.Length == 0 && url.Fragment.Length == 0 && url.UserInfo.Length == 0;
}
