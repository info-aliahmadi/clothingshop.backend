using Hydra.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Hydra.Order.Core.Interfaces.Zarinpal;
using NSubstitute;

namespace Hydra.IntegrationTests.Infrastructure;

public sealed class HydraFactory(string connection, Action<IServiceCollection>? configure = null) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:DefaultConnection", connection)
            .UseSetting("CacheProvider", "inmemory")
            .UseSetting("CoreOrigin:Url", "https://shop.test")
            .UseSetting("Authentication:Schemes:Bearer:Authority", "https://auth.test")
            .UseSetting("Authentication:Schemes:Bearer:Secret", Guid.NewGuid().ToString("N"));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IZarinpalClientService>();
            services.AddSingleton(Substitute.For<IZarinpalClientService>());
            // Apply scenario-specific gateway doubles after the shared test registrations.
            configure?.Invoke(services);
        });
    }
}

[Collection(nameof(PostgresFixture))]
public abstract class ApiTest(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly string connection = postgres.NewDatabase();
    private HydraFactory factory = null!;
    protected HttpClient Client { get; private set; } = null!;

    protected virtual void ConfigureServices(IServiceCollection services) { }

    public async Task InitializeAsync()
    {
        factory = new HydraFactory(connection, ConfigureServices);
        await WithDatabaseAsync(async db =>
        {
            var actual = new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString());
            if (actual.Database != new NpgsqlConnectionStringBuilder(connection).Database)
                throw new InvalidOperationException("Unexpected test database configuration.");
            await db.Database.MigrateAsync();
        });
        Client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    }

    protected Task WithDatabaseAsync(Func<ApplicationDbContext, Task> action) =>
        WithServiceAsync(action);

    protected async Task WithServiceAsync<T>(Func<T, Task> action) where T : notnull
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<T>());
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        await factory.DisposeAsync();
    }
}
