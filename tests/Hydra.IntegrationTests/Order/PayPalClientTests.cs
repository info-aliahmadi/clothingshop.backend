using Hydra.Order.Api.Endpoints;
using Hydra.Order.Core.Interfaces.Zarinpal;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Hydra.Kernel.Api;
using Hydra.Order.Core.Models.Paypal;
using System.Net;
using System.Text.Json;
using Hydra.Order.Api.Services;
using Hydra.Order.Core.Interfaces.Paypal;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Hydra.IntegrationTests.Order;

public class PayPalClientTests
{
    private static PayPalOptions Options() => new()
    {
        ClientId = "demo", ClientSecret = "dummy", CallbackUrl = "https://shop.test/payment/paypal/callback"
    };

    [Fact]
    public void BothGatewaysKeepIndependentBaseAddressesInOneCheckout()
    {
        // Resolve the actual registrations without making any network requests.
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:Payment:PayPal:ClientId"] = "demo",
            ["Authentication:Payment:PayPal:ClientSecret"] = "dummy",
            ["Authentication:Payment:PayPal:CallbackUrl"] = "https://shop.test/paypal",
            ["Authentication:Payment:Zarinpal:MerchantId"] = "merchant",
            ["Authentication:Payment:Zarinpal:BaseUrl"] = "https://sandbox.zarinpal.com",
            ["Authentication:Payment:Zarinpal:CallbackUrl"] = "https://shop.test/zarinpal"
        }).Build();
        var services = new ServiceCollection();
        services.AddLocalization();
        new OrderModule().RegisterModules(services, configuration);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var checkout = scope.ServiceProvider;
        checkout.GetRequiredService<IPaypalClientService>();
        checkout.GetRequiredService<IZarinpalClientService>();
        var paypal = checkout.GetRequiredKeyedService<HttpClient>(nameof(PaypalClientService));
        var zarinpal = checkout.GetRequiredKeyedService<HttpClient>(nameof(ZarinpalClientService));
        paypal.BaseAddress!.Host.ShouldBe("api-m.sandbox.paypal.com");
        paypal.Timeout.ShouldBe(TimeSpan.FromSeconds(25));
        zarinpal.BaseAddress!.Host.ShouldBe("sandbox.zarinpal.com");
    }

    private static PaypalClientService Client(HttpClient http)
    {
        var options = Substitute.For<IOptionsSnapshot<PayPalOptions>>();
        options.Value.Returns(Options());
        // Exercise the shared API transport with a simulated gateway.
        return new PaypalClientService(new ApiClient(http), options);
    }

    // The processor must return to the correct purchase flow on both success and cancellation.
    [Theory]
    [InlineData("gift-card-8", "giftCard")]
    [InlineData("credit-topup-9", "creditTopUp")]
    public async Task FundingReturnUrlsPreservePurpose(string reference, string purpose)
    {
        using var http = new HttpClient(new PayPalHandler(purpose: purpose));
        await Client(http).CreateOrderAsync(15.75m, "EUR", reference);
    }

    [Fact]
    public async Task RedirectApproveAndCaptureWithStableReplayKey()
    {
        var handler = new PayPalHandler();
        using var http = new HttpClient(handler);
        var service = Client(http);
        var created = await service.CreateOrderAsync(15.75m, "EUR", "123");
        created.ApprovalUrl.ShouldStartWith("https://www.sandbox.paypal.com/");
        var expected = new PayPalPayment(created.Id, "123", 15.75m, "EUR");
        (await service.GetCompletedCaptureAsync(expected)).ShouldBeNull();
        (await service.CaptureOrderAsync(expected)).ShouldBe("RECEIPT1");
        (await service.CaptureOrderAsync(expected)).ShouldBe("RECEIPT1");
        handler.Keys.Distinct().Count().ShouldBe(1);
    }

    [Fact]
    public async Task DeclineIsDistinctFromAnUncertainCapture()
    {
        using var http = new HttpClient(new PayPalHandler("DECLINED"));
        await Should.ThrowAsync<PayPalDeclinedException>(() =>
            Client(http).CaptureOrderAsync(new PayPalPayment("ORDER1", "123", 15.75m, "EUR")));
    }

    [Theory]
    [InlineData("PENDING", "15.75", "EUR", "123")]
    [InlineData("COMPLETED", "20.00", "EUR", "123")]
    [InlineData("COMPLETED", "15.75", "USD", "123")]
    [InlineData("COMPLETED", "15.75", "EUR", "124")]
    public async Task RejectsWrongOrPendingCapture(string status, string amount, string currency, string reference)
    {
        using var http = new HttpClient(new PayPalHandler(status, amount, currency, reference));
        var service = Client(http);
        await Should.ThrowAsync<InvalidDataException>(() =>
            service.CaptureOrderAsync(new PayPalPayment("ORDER1", "123", 15.75m, "EUR")));
    }

    // Validate the outbound PayPal contract without sending credentials or creating real orders.
    private sealed class PayPalHandler(string status = "COMPLETED", string value = "15.75",
        string currency = "EUR", string reference = "123", string? purpose = null) : HttpMessageHandler
    {
        public List<string> Keys { get; } = [];
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            request.RequestUri!.Host.ShouldBe("api-m.sandbox.paypal.com");
            var path = request.RequestUri.AbsolutePath;
            if (path == "/v1/oauth2/token")
            {
                request.Headers.Authorization!.Scheme.ShouldBe("Basic");
                return Reply(new { access_token = "test" });
            }
            request.Headers.Authorization!.ToString().ShouldBe("Bearer test");
            if (path == "/v2/checkout/orders")
            {
                var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token)).RootElement;
                body.GetProperty("purchase_units")[0].GetProperty("amount").GetProperty("value").GetString().ShouldBe("15.75");
                var experience = body.GetProperty("payment_source").GetProperty("paypal").GetProperty("experience_context");
                var callback = "https://shop.test/payment/paypal/callback" + (purpose == null ? "" : "?purpose=" + purpose);
                experience.GetProperty("return_url").GetString().ShouldBe(callback);
                experience.GetProperty("cancel_url").GetString().ShouldBe(callback + (purpose == null ? "?" : "&") + "cancelled=1");
                return Reply(new { id = "ORDER1", links = new[] { new { rel = "payer-action",
                    href = "https://www.sandbox.paypal.com/checkoutnow?token=ORDER1" } } });
            }
            var amount = new { value = "15.75", currency_code = "EUR" };
            if (request.Method == HttpMethod.Get)
                return Reply(new { id = "ORDER1", status = "APPROVED", purchase_units = new[] { new { reference_id = reference, amount } } });
            path.ShouldBe("/v2/checkout/orders/ORDER1/capture");
            Keys.Add(request.Headers.GetValues("PayPal-Request-Id").Single());
            var captures = new[] { new { id = "RECEIPT1", status, final_capture = true, amount = new { value, currency_code = currency } } };
            return Reply(new { id = "ORDER1", status = "COMPLETED",
                purchase_units = new[] { new { reference_id = reference, amount, payments = new { captures } } } });
        }

        private static HttpResponseMessage Reply(object body) =>
            new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(body)) };
    }
}
