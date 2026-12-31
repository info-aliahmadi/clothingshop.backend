using Hydra.Infrastructure.Notification.Email.Setting;
using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Interfaces.Shipping;
using Hydra.Kernel;
using Hydra.Kernel.Enums;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Models;
using Microsoft.Extensions.Options;

namespace Hydra.Order.Api.Services;

/// <summary>Resolves the active gateway once per request from the saved selection and deployed options.</summary>
public sealed class CheckoutGateway
{
    private readonly IShippingCalculator _shipping;

    public CheckoutGateway(IShippingCalculator shipping, IOptionsSnapshot<CheckoutSettings> checkout, PaymentProviderCatalog providers,
        IWalletSettingService wallet, IGiftCardSettingService cards, ISmtpSettingService smtp)
    {
        _shipping = shipping;
        Settings = checkout.Value;

        if (Settings.OnlineEnabled) Provider = providers.Resolve(Settings.Provider, Settings.Unit);
        SmtpAvailable = smtp.Snapshot.Value?.IsEnabled == true;
        Wallet = new(wallet.Snapshot.Value ?? new() { Enabled = false },
            cards.Snapshot.Value ?? new() { Enabled = false }, Settings.Unit, Provider.HasValue, SmtpAvailable);
    }

    public CheckoutSettings Settings { get; }
    public PaymentProvider? Provider { get; }
    public PaymentMethod? Method => Provider.HasValue ? PaymentMethod.Online : null;

    public bool SmtpAvailable { get; }
    public WalletPolicy Wallet { get; }

    // The guest storefront only needs the rate and eligibility threshold.
    public Result<object> PublicShipping() => new()
    {
        Data = new
        {
            Currency = Settings.Unit,
            ShippingAvailable = _shipping.Available,
            ShippingCost = _shipping.Available ? _shipping.Settings.Cost : 0m,
            FreeShippingThreshold = _shipping.Available ? _shipping.Settings.FreeShippingThreshold : null
        }
    };

    // Keep credentials, merchant identifiers and provider endpoints off the public contract.
    public Result<object> PublicSettings() => new()
    {
        Data = new
        {
            Method,
            Provider,
            Wallet,
            Currency = Settings.Unit,
            // The storefront previews the same policy the order service enforces.
            ShippingAvailable = _shipping.Available,
            ShippingRevision = _shipping.Revision,
            ShippingMethodId = _shipping.Settings.Method,
            ShippingPaymentMode = _shipping.Settings.PaymentMode.ToString(),
            ShippingCost = _shipping.Available ? _shipping.Settings.Cost : 0m,
            FreeShippingThreshold = _shipping.Available ? _shipping.Settings.FreeShippingThreshold : null,
            Settings.GiftWrapEnabled,
            GiftWrapAmount = Settings.Wrap
        }
    };
}
