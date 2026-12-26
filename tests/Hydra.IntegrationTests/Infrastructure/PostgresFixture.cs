using Npgsql;

namespace Hydra.IntegrationTests.Infrastructure;

[CollectionDefinition(nameof(PostgresFixture), DisableParallelization = true)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture> { }

public sealed class PostgresFixture : IAsyncLifetime
{
    private LocalPostgres? local;
    private string connection = null!;

    public async Task InitializeAsync()
    {
        local = new LocalPostgres(LocalPostgres.FindBin());
        connection = await local.StartAsync();
    }

    public string NewDatabase() => new NpgsqlConnectionStringBuilder(connection)
    {
        Database = $"hydra_test_{Guid.NewGuid():N}", Pooling = false
    }.ConnectionString;

    public async Task DisposeAsync()
    {
        if (local != null)
            await local.DisposeAsync();
    }
}
