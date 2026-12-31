using Hydra.Order.Core.Interfaces.Settings;
using Hydra.Order.Core.Models.Settings;
using Hydra.Order.Core.Models.Paypal;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Models.Zarinpal;
using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.IntegrationTests.Infrastructure;
using Hydra.Kernel.Enums;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Interfaces.Paypal;
using Hydra.Order.Core.Interfaces.Zarinpal;
using Hydra.Order.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using OrderRow = Hydra.Ecommerce.Core.Domain.Order;
using PaymentRow = Hydra.Ecommerce.Core.Domain.Payment;

namespace Hydra.IntegrationTests.Order;

public class PayPalCheckoutTests(PostgresFixture postgres) : ApiTest(postgres)
{
    private readonly IPaypalClientService paypal = Substitute.For<IPaypalClientService>();
    private string provider = "PayPal";

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(paypal);
        services.AddSingleton(Substitute.For<IAdminNotificationService>());
        services.AddSingleton(Substitute.For<ICustomerNotificationService>());
        services.PostConfigure<ZarinpalOptions>(z =>
        {
            z.MerchantId = "test";
            z.BaseUrl = "https://sandbox.zarinpal.com";
            z.CallbackUrl = "https://shop.test/payment/zarinpal/callback";
        });
        services.PostConfigure<CheckoutSettings>(s =>
        {
            s.Provider = provider;
            s.Currency = provider == "PayPal" ? "USD" : "IRT";
        });
        services.PostConfigure<PayPalOptions>(p =>
        {
            p.ClientId = "test";
            p.ClientSecret = "dummy";
            p.CallbackUrl = "https://shop.test/payment/paypal/callback";
        });
    }

    [Fact]
    public async Task BothPurchasesFollowZarinpalAndRejectStaleCurrency()
    {
        provider = "Zarinpal";
        var buyer = new User { UserName = "toman-buyer" };
        await WithDatabaseAsync(async db => { db.Add(buyer); await db.SaveChangesAsync(); });
        await WithServiceAsync<IZarinpalClientService>(z =>
        {
            z.CreatePaymentAsync(Arg.Any<string>(), 75000, Arg.Any<string?>(), Arg.Any<string?>())
                .Returns(call => new Result<ZarinpalCreatePaymentResponse> { Data = new()
                {
                    data = new() { authority = call.ArgAt<string>(0) }, RedirectUrl = "https://sandbox.zarinpal.com/"
                } });
            return Task.CompletedTask;
        });
        await WithServiceAsync<ICreditService>(async credit =>
        {
            (await credit.CreateTopUpAsync(buyer.Id, new() { Amount = 75000, CurrencyType = CurrencyType.Euro }))
                .Succeeded.ShouldBeFalse();
            (await credit.CreateTopUpAsync(buyer.Id, new() { Amount = 75000 })).Succeeded.ShouldBeTrue();
        });
        await WithServiceAsync<IGiftCardService>(async cards =>
        {
            (await cards.PurchaseAsync(buyer.Id, new() { Amount = 75000, PaymentProviderId = PaymentProvider.PayPal }))
                .Succeeded.ShouldBeFalse();
            (await cards.PurchaseAsync(buyer.Id, new() { Amount = 75000 })).Succeeded.ShouldBeTrue();
        });
        await WithDatabaseAsync(async db =>
        {
            var attempts = await db.Set<PaymentRow>().ToListAsync();
            attempts.Count.ShouldBe(2);
            attempts.All(p => p.PaymentProviderId == PaymentProvider.Zarinpal && p.PaymentMethodId == PaymentMethod.Online)
                .ShouldBeTrue();
        });
        paypal.ReceivedCalls().ShouldBeEmpty();
    }

    // Both purchase types must settle once, in their original currency, after a provider change.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FundingUsesTheSelectedProviderAndOriginalCurrency(bool gift)
    {
        var buyer = new User { UserName = "funding-buyer" };
        await WithDatabaseAsync(async db =>
        {
            db.Add(new StoreCreditAccount { User = buyer, CurrencyType = CurrencyType.Toman, AvailableBalance = 100000m });
            await db.SaveChangesAsync();
        });
        paypal.CreateOrderAsync(12.34m, "USD", Arg.Any<string>()).Returns(new PayPalOrder("FUND1", "https://www.sandbox.paypal.com/"));
        if (gift)
            await WithServiceAsync<IGiftCardService>(async service =>
                (await service.PurchaseAsync(buyer.Id, new() { Amount = 12.34m, CurrencyType = CurrencyType.Dollar })).Succeeded.ShouldBeTrue());
        else
            await WithServiceAsync<ICreditService>(async service =>
                (await service.CreateTopUpAsync(buyer.Id, new() { Amount = 12.34m, CurrencyType = CurrencyType.Dollar })).Succeeded.ShouldBeTrue());

        var reference = "";
        await WithDatabaseAsync(async db =>
        {
            var payment = await db.Set<PaymentRow>().SingleAsync();
            payment.PaymentMethodId.ShouldBe(PaymentMethod.Online);
            payment.PaymentProviderId.ShouldBe(PaymentProvider.PayPal);
            reference = gift ? $"gift-card-{payment.GiftCardPurchaseId}" : $"credit-topup-{payment.CreditTopUpId}";
        });
        await paypal.Received(1).CreateOrderAsync(12.34m, "USD", reference);
        var expected = new PayPalPayment("FUND1", reference, 12.34m, "USD");
        paypal.GetCompletedCaptureAsync(expected).Returns((string?)null);
        paypal.CaptureOrderAsync(expected).Returns("CAPTURE1");
        provider = "Disabled";
        for (var i = 0; i < 2; i++)
        {
            if (gift)
                await WithServiceAsync<IGiftCardService>(async service =>
                {
                    var result = await service.ConfirmPurchaseAsync(buyer.Id, new() { Authority = "FUND1" });
                    result.Succeeded.ShouldBeTrue(result.Message);
                });
            else
                await WithServiceAsync<ICreditService>(async service =>
                {
                    var result = await service.ConfirmTopUpAsync(buyer.Id, new() { Authority = "FUND1" });
                    result.Succeeded.ShouldBeTrue(result.Message);
                    result.Data.AvailableBalance.ShouldBe(12.34m);
                });
        }
        await paypal.Received(1).CaptureOrderAsync(expected);
        await WithDatabaseAsync(async db =>
        {
            (await db.Set<StoreCreditAccount>().SingleAsync(a => a.CurrencyType == CurrencyType.Toman)).AvailableBalance.ShouldBe(100000m);
            if (gift)
            {
                var card = await db.Set<GiftCard>().SingleAsync();
                card.CurrencyType.ShouldBe(CurrencyType.Dollar);
                card.InitialValue.ShouldBe(12.34m);
            }
            else (await db.Set<StoreCreditTransaction>().CountAsync()).ShouldBe(1);
        });
    }

    [Fact]
    public async Task CheckoutUsesServerPricesReservesStockAndRejectsAnInactiveMethod()
    {
        // Exercise the real saved policy before checkout, including the customer's opposite preference.
        await WithServiceAsync<IShippingSettingService>(async settings =>
            (await settings.SaveAsync(new ShippingOptions
            {
                Policy = ShippingPolicy.FixedRate, Cost = 3.75m, PaymentMode = ShippingPaymentMode.PayOnDelivery
            })).Succeeded.ShouldBeTrue());
        var address = new Address
        {
            User = new User { UserName = "buyer" }, Title = "Home", City = "City", ZipPostalCode = "12345",
            Address1 = "Street", PhoneNumber = "123456789", CreatedOnUtc = DateTime.UtcNow
        };
        var variant = new ProductVariant
        {
            SKU = "coat-red", SellPrice = 10.25m,
            Product = new Hydra.Ecommerce.Core.Domain.Product
            {
                CurrencyType = CurrencyType.Dollar, Name = "Coat", SKU = "coat", Slug = "coat",
                FullDescription = "Winter coat", TaxCategory = new TaxCategory { Name = "Clothing" }
            },
            ProductInventory = new ProductInventory { StockQuantity = 5, CreatedDatetime = DateTime.UtcNow }
        };
        await WithDatabaseAsync(async db =>
        {
            var state = await db.Set<StateProvince>().FirstAsync();
            address.CountryId = state.CountryId;
            address.StateProvinceId = state.Id;
            db.AddRange(address, variant);
            await db.SaveChangesAsync();
        });
        var request = new CreateOrderRequest
        {
            AddressId = address.Id, FinalPrice = 20.50m, PaymentMethodId = PaymentMethod.Online, PaymentProviderId = PaymentProvider.Zarinpal,
            Items = [new() { ProductVariantId = variant.Id, Quantity = 2, UnitPrice = 1m }]
        };
        paypal.CreateOrderAsync(20.50m, "USD", Arg.Any<string>()).Returns(new PayPalOrder("REMOTE1",
            "https://www.sandbox.paypal.com/checkoutnow?token=REMOTE1"));
        await WithServiceAsync<IOrderService>(async service =>
        {
            (await service.CreateOrder(address.UserId, request)).Succeeded.ShouldBeFalse();
            // Neither an outdated provider nor an offline method can override checkout.
            request.PaymentProviderId = PaymentProvider.PayPal;
            request.PaymentMethodId = PaymentMethod.BankTransfer;
            (await service.CreateOrder(address.UserId, request)).Succeeded.ShouldBeFalse();
            request.PaymentMethodId = PaymentMethod.Online;
            var result = await service.CreateOrder(address.UserId, request);
            result.Succeeded.ShouldBeTrue(result.Message);
            result.Data.TransactionTrackingCode.ShouldBe("REMOTE1");
        });
        await WithDatabaseAsync(async db =>
        {
            var order = await db.Set<OrderRow>().SingleAsync();
            order.PaymentMethodId.ShouldBe(PaymentMethod.Online);
            order.PaymentProviderId.ShouldBe(PaymentProvider.PayPal);
            order.UserCurrencyType.ShouldBe(CurrencyType.Dollar);
            order.ShippingMethodId.ShouldBe(ShippingMethod.Ground);
            order.ShippingAmount.ShouldBe(3.75m);
            order.PayShippingNow.ShouldBeFalse();
            order.FinalPrice.ShouldBe(20.50m);
            order.PaymentId.ShouldBe((await db.Set<PaymentRow>().SingleAsync()).Id);
            (await db.Set<ProductInventory>().SingleAsync(i => i.VariantId == variant.Id)).ReservedQuantity.ShouldBe(2);
            await paypal.Received(1).CreateOrderAsync(20.50m, "USD", order.Id.ToString());
        });
    }

    [Fact]
    public async Task OrderUsesSelectedProviderAndReconcilesInterruptedCaptureEvenAfterSwitch()
    {
        var order = new OrderRow
        {
            User = new User { UserName = "buyer" }, AddressSnapshot = "test", CustomerIp = "localhost",
            OrderStatusId = OrderStatus.Pending, PaymentStatusId = PaymentStatus.Pending,
            PaymentMethodId = PaymentMethod.Online, PaymentProviderId = PaymentProvider.PayPal, UserCurrencyType = CurrencyType.Dollar,
            FinalPrice = 19.99m, TotalAmount = 19.99m, CreatedOnUtc = DateTime.UtcNow
        };
        await WithDatabaseAsync(async db =>
        {
            db.Add(order);
            await db.SaveChangesAsync();
        });
        var expected = new PayPalPayment("ORDER123", order.Id.ToString(), 19.99m, "USD");
        paypal.CreateOrderAsync(19.99m, "USD", expected.Reference)
            .Returns(new PayPalOrder(expected.Id, "https://www.sandbox.paypal.com/checkoutnow?token=ORDER123"));
        await WithServiceAsync<IOrderService>(async service =>
        {
            var prepared = await service.RetryPayment(order.UserId, order.Id);
            prepared.Succeeded.ShouldBeTrue(prepared.Message);
            prepared.Data.TransactionTrackingCode.ShouldBe(expected.Id);
            prepared.Data.RedirectUrl.ShouldContain("sandbox.paypal.com");
        });
        // Simulate a provider switch after approval while the original payment still needs reconciliation.
        provider = "Disabled";
        var callback = new ConfirmOrderRequest { Authority = expected.Id, Status = "OK" };
        paypal.GetCompletedCaptureAsync(expected).Returns(Task.FromResult<string?>(null), Task.FromResult<string?>("CAPTURE1"));
        paypal.CaptureOrderAsync(expected).Returns(Task.FromException<string>(new TimeoutException()));
        await WithServiceAsync<IOrderService>(async service =>
        {
            (await service.ConfirmOrder(order.UserId + 1, callback)).Succeeded.ShouldBeFalse();
            await paypal.DidNotReceive().GetCompletedCaptureAsync(expected);
            (await service.ConfirmOrder(order.UserId, callback)).Succeeded.ShouldBeFalse();
        });
        await WithDatabaseAsync(async db =>
        {
            var payment = await db.Set<PaymentRow>().SingleAsync();
            payment.Status.ShouldBe(PaymentStatus.CapturePending);
            payment.PaymentMethodId.ShouldBe(PaymentMethod.Online);
            payment.PaymentProviderId.ShouldBe(PaymentProvider.PayPal);
            payment.Amount.ShouldBe(19.99m);
        });
        await WithServiceAsync<IOrderService>(async service =>
        {
            var result = await service.RetryPayment(order.UserId, order.Id);
            result.Succeeded.ShouldBeTrue(result.Message);
            result.Data.RedirectUrl.ShouldBeEmpty();
        });
        await WithServiceAsync<IOrderService>(async service =>
            (await service.ConfirmOrder(order.UserId, callback)).Succeeded.ShouldBeTrue());
        await paypal.Received(1).CaptureOrderAsync(expected);
        await WithServiceAsync<IZarinpalClientService>(z =>
        {
            z.ReceivedCalls().ShouldBeEmpty();
            return Task.CompletedTask;
        });
        await WithDatabaseAsync(async db =>
        {
            var saved = await db.Set<OrderRow>().SingleAsync();
            saved.PaymentStatusId.ShouldBe(PaymentStatus.Paid);
            saved.OrderStatusId.ShouldBe(OrderStatus.Processing);
            var paid = await db.Set<PaymentRow>().SingleAsync();
            paid.Id.ShouldBe(saved.PaymentId!.Value);
            paid.PaymentTrackingCode.ShouldBe("CAPTURE1");
        });
    }
}
