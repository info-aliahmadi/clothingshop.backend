using Hydra.IntegrationTests.Infrastructure;
using Hydra.Order.Api.Services;
using Hydra.Order.Core.Interfaces.Settings;

namespace Hydra.IntegrationTests.Order;

public class WalletSettingsTests(PostgresFixture postgres) : ApiTest(postgres)
{
    [Fact]
    public async Task WalletChangesReachCheckoutAndRejectStaleWrites()
    {
        await WithServiceAsync<IWalletSettingService>(async service =>
        {
            var snapshot = service.Snapshot;
            var options = service.Current;
            options.Enabled = false;
            (await service.SaveAsync(options, revision: snapshot.Revision)).Succeeded.ShouldBeTrue();
            (await service.ResetAsync(revision: snapshot.Revision)).Succeeded.ShouldBeFalse();
        });
        await WithServiceAsync<CheckoutGateway>(gateway =>
        {
            gateway.Wallet.AllowCheckout.ShouldBeFalse();
            gateway.Wallet.AllowRedemption.ShouldBeFalse();
            return Task.CompletedTask;
        });
        await WithServiceAsync<IWalletSettingService>(async service =>
            (await service.ResetAsync(revision: service.Snapshot.Revision)).Succeeded.ShouldBeTrue());
    }
}
