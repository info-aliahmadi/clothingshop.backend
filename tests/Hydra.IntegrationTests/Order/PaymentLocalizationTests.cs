using System.Globalization;
using Hydra.Kernel.Resources;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Hydra.IntegrationTests.Order;

public class PaymentLocalizationTests
{
    // Exercise compiled resources with the same localizer that supplies Result messages.
    [Theory]
    [InlineData("en-US")]
    [InlineData("fa-IR")]
    [InlineData("ar-SA")]
    public void PaymentMessagesResolveForEachSupportedLanguage(string culture)
    {
        using var services = new ServiceCollection().AddLogging().AddLocalization().BuildServiceProvider();
        var localizer = services.GetRequiredService<IStringLocalizer<SharedResource>>();
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            string[] keys =
            [
                "OnlinePaymentsUnavailable",
                "PaymentAlreadyProcessed",
                "GiftCardCurrencyMismatch",
                "WithdrawalRequiresToman",
                "CheckoutPaymentSettingsChanged",
                "ProductCurrencyMismatch",
                "OriginalGatewayUnavailable",
                "PaymentPreparationFailed",
                "PaymentReferenceRequired",
                "PaymentMethodUnavailable",
                "PaymentAttemptInactive",
                "PayPalPaymentUnconfirmed",
                "PayPalPaymentDeclined",
                "ZarinpalNotConfigured",
                "ZarinpalCreationFailed",
                "ZarinpalVerificationFailed",
                "PaymentVerificationFailed",
                "PaymentReconciliationRequired",
            ];
            foreach (var key in keys)
            {
                var message = localizer[key];
                message.ResourceNotFound.ShouldBeFalse(key);
                message.Value.ShouldNotBeNullOrWhiteSpace(key);
                if (culture != "en-US")
                    message.Value.Any(c => c is >= '\u0600' and <= '\u06ff').ShouldBeTrue(key);
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
