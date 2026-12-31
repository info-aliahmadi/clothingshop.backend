using Hydra.Auth.Domain;
using PaymentRow = Hydra.Ecommerce.Core.Domain.Payment;
using Hydra.Ecommerce.Core.Enums;
using Hydra.IntegrationTests.Infrastructure;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Interfaces.Zarinpal;
using Hydra.Order.Core.Models;
using Hydra.Order.Core.Models.Zarinpal;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace Hydra.IntegrationTests.Order;

public class PaymentTests(PostgresFixture postgres) : ApiTest(postgres)
{
    private readonly PaymentRow payment = new()
    {
        User = new User { UserName = "buyer" }, Amount = 125000,
        PaymentMethodId = PaymentMethod.Online, PaymentProviderId = PaymentProvider.Zarinpal,
         Status = PaymentStatus.Pending, TransactionTrackingCode = "test-authority",
        CreatedOnUtc = DateTime.UtcNow
    };

    private Task SeedAsync() => WithDatabaseAsync(async db =>
    {
        db.Add(payment);
        await db.SaveChangesAsync();
    });

    private Task VerifyAsync(ResultStatusEnum expected) => WithServiceAsync<IPaymentService>(async service =>
    {
        var result = await service.VerifyPayment(new ConfirmOrderRequest
        {
            Authority = "test-authority", Status = "OK"
        }, PaymentPurpose.Order);
        result.Status.ShouldBe(expected, result.Message);
        if (result.Succeeded)
        {
            result.Data.PaymentId.ShouldBe(payment.Id);
            result.Data.PaymentTrackingCode.ShouldBe("98765");
        }
    });

    // An online method alone cannot identify a provider.
    [Theory]
    [InlineData(null)]
    [InlineData((PaymentProvider)99)]
    public async Task UnknownProviderCannotVerifyAnOnlineAttempt(PaymentProvider? provider)
    {
        payment.PaymentProviderId = provider;
        await SeedAsync();
        await VerifyAsync(ResultStatusEnum.Failed);
        await WithServiceAsync<IZarinpalClientService>(gateway =>
        {
            gateway.ReceivedCalls().ShouldBeEmpty();
            return Task.CompletedTask;
        });
    }

    // Missing and unregistered methods must never send an authority to Zarinpal.
    [Theory]
    [InlineData(null)]
    [InlineData(PaymentMethod.BankTransfer)]
    public async Task VerifyPayment_UnknownMethodDoesNotContactZarinpal(PaymentMethod? method)
    {
        payment.PaymentMethodId = method;
        await SeedAsync();
        await VerifyAsync(ResultStatusEnum.Failed);
        await WithServiceAsync<IZarinpalClientService>(gateway =>
        {
            gateway.ReceivedCalls().ShouldBeEmpty();
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task VerifyPayment_RepeatedCallback_VerifiesStoredAmountOnlyOnce()
    {
        await SeedAsync();
        await WithServiceAsync<IZarinpalClientService>(async gateway =>
        {
            gateway.VerifyPaymentAsync(125000, "test-authority").Returns(
                new Result<ZarinpalVerifyPaymentResponse> { Data = new() { data = new() { code = 100, ref_id = 98765 } } });

            await VerifyAsync(ResultStatusEnum.Succeeded);
            await VerifyAsync(ResultStatusEnum.Succeeded);

            gateway.ReceivedCalls().Count().ShouldBe(1);
            await gateway.Received().VerifyPaymentAsync(125000, "test-authority");
        });
        await WithDatabaseAsync(async db =>
        {
            var saved = await db.Set<PaymentRow>().SingleAsync();
            saved.Status.ShouldBe(PaymentStatus.Paid);
            saved.PaymentTrackingCode.ShouldBe("98765");
            saved.PaymentDateUtc.ShouldNotBeNull();
        });
    }

    [Fact]
    public async Task VerifyPayment_GatewayRejectsPayment_PersistsFailureWithoutReceipt()
    {
        await SeedAsync();
        await WithServiceAsync<IZarinpalClientService>(async gateway =>
        {
            gateway.VerifyPaymentAsync(125000, "test-authority").Returns(
                new Result<ZarinpalVerifyPaymentResponse> { Status = ResultStatusEnum.Failed });
            await VerifyAsync(ResultStatusEnum.Failed);
        });
        await WithDatabaseAsync(async db =>
        {
            var saved = await db.Set<PaymentRow>().SingleAsync();
            saved.Status.ShouldBe(PaymentStatus.Failed);
            saved.PaymentTrackingCode.ShouldBeNull();
            saved.PaymentDateUtc.ShouldBeNull();
        });
    }

    [Fact]
    public async Task VerifyPayment_CreditTopUpCannotPayForOrder()
    {
        payment.Purpose = PaymentPurpose.CreditTopUp;
        await SeedAsync();
        await VerifyAsync(ResultStatusEnum.NotFound);
        await WithServiceAsync<IZarinpalClientService>(gateway =>
        {
            gateway.ReceivedCalls().ShouldBeEmpty();
            return Task.CompletedTask;
        });
        await WithDatabaseAsync(async db => (await db.Set<PaymentRow>().SingleAsync()).Status.ShouldBe(PaymentStatus.Pending));
    }

    [Fact]
    public async Task GetMyPaymentById_OnlyOwnerCanReadReceipt()
    {
        await SeedAsync();
        await WithServiceAsync<IPaymentService>(async service =>
        {
            var owner = await service.GetMyPaymentById(payment.UserId, payment.Id);
            owner.Data.Id.ShouldBe(payment.Id);
            var other = await service.GetMyPaymentById(payment.UserId + 1, payment.Id);
            other.Status.ShouldBe(ResultStatusEnum.NotFound);
            other.Data.ShouldBeNull();
        });
    }
}
