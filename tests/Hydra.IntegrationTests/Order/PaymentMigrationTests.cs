using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OrderRow = Hydra.Ecommerce.Core.Domain.Order;
using PaymentRow = Hydra.Ecommerce.Core.Domain.Payment;

namespace Hydra.IntegrationTests.Order;

public class PaymentMigrationTests(PostgresFixture postgres) : ApiTest(postgres)
{
    [Fact]
    public Task LegacyMethodsRoundTripWithoutReassigningOfflinePayments() => WithDatabaseAsync(async db =>
    {
        // Only this test's disposable database is downgraded. Seed both tables with every old value.
        var user = new User { UserName = "migration-buyer" };
        // A pre-migration wallet is always in tomans, even when the current shop uses PayPal.
        db.Add(new Hydra.Ecommerce.Core.Domain.StoreCreditAccount { User = user, AvailableBalance = 150000 });
        foreach (var method in new[] { PaymentMethod.Online, PaymentMethod.Online, PaymentMethod.BankTransfer, PaymentMethod.CashOnDelivery })
        {
            PaymentProvider? provider = method != PaymentMethod.Online ? null :
                db.ChangeTracker.Entries<OrderRow>().Any() ? PaymentProvider.PayPal : PaymentProvider.Zarinpal;
            db.Add(new OrderRow { User = user, CustomerIp = "localhost", AddressSnapshot = "test",
                PaymentMethodId = method, PaymentProviderId = provider, CreatedOnUtc = DateTime.UtcNow });
            db.Add(new PaymentRow { User = user, PaymentMethodId = method, PaymentProviderId = provider,
                CreatedOnUtc = DateTime.UtcNow });
        }
        db.Add(new PaymentRow { User = user, CreatedOnUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261227214626_VariantSettings");
        var legacy = await db.Database.SqlQueryRaw<short?>(
            "SELECT payment_type_id FROM \"Sale\".\"Payment\" ORDER BY payment_type_id").ToListAsync();
        legacy.ShouldBe(new short?[] { 0, 1, 2, 3, null });
        await migrator.MigrateAsync();

        var wallet = await db.Set<Hydra.Ecommerce.Core.Domain.StoreCreditAccount>().SingleAsync();
        wallet.CurrencyType.ShouldBe(Hydra.Kernel.Enums.CurrencyType.Toman);
        wallet.AvailableBalance.ShouldBe(150000m);
        var payments = await db.Set<PaymentRow>().OrderBy(p => p.Id).ToListAsync();
        var orders = await db.Set<OrderRow>().OrderBy(o => o.Id).ToListAsync();
        var expected = new PaymentProvider?[] { PaymentProvider.Zarinpal, PaymentProvider.PayPal, null, null };
        orders.Select(o => o.PaymentProviderId).ShouldBe(expected);
        orders.Select(o => o.PaymentMethodId).ShouldBe(new[] { PaymentMethod.Online, PaymentMethod.Online,
            PaymentMethod.BankTransfer, PaymentMethod.CashOnDelivery });
        payments.Select(p => p.PaymentProviderId).ShouldBe(expected.Append(null));
        payments.Select(p => p.PaymentMethodId).ShouldBe(orders.Select(o => (PaymentMethod?)o.PaymentMethodId).Append(null));
    });
}
