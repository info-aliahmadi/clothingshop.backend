using Hydra.Auth.Service;
using Hydra.Infrastructure.Data;
using Hydra.Kernel.Setting.Interface;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Hydra.Web.Installation;

internal static class DatabaseInstallation
{
    internal static async Task<int> Apply(IServiceProvider services, NpgsqlConnectionStringBuilder target,
        InstallRequest request, Seed seed)
    {
        await using var guard = new NpgsqlConnection(target.ConnectionString);
        try { await guard.OpenAsync(); }
        catch (PostgresException ex) when (ex.SqlState == "3D000" && seed.CreateIfMissing)
        {
            await CreateDatabase(target);
            await guard.OpenAsync();
        }

        // A non-pooled session holds the lock across migrations, which manage their own transactions.
        await using var acquire = new NpgsqlCommand("SELECT pg_try_advisory_lock(584398302)", guard);
        if (await acquire.ExecuteScalarAsync() is not true) return DatabaseCommand.Busy;
        var state = await Claim(guard, request.InstallationId);
        if (state != -1) return state;

        var db = services.GetRequiredService<ApplicationDbContext>();
        try { await db.Database.MigrateAsync(); }
        catch (Exception) { return DatabaseCommand.Migration; }

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(584398301)");
        foreach (var initializer in services.GetServices<ISettingInitializer>())
            await initializer.InitializeAsync(CancellationToken.None);
        await VariantSeeder.Apply(db, seed.Variants);
        var owner = seed.Administrator;
        if (!await services.GetRequiredService<InitialAdministrator>()
            .CreateAsync(owner.Name, owner.Email, owner.Phone, request.Password))
            return DatabaseCommand.Administrator;

        // A retry after a lost response must never recreate or reset the administrator.
        var changed = await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE public.hydra_installation SET completed = true WHERE id = {request.InstallationId} AND NOT completed");
        if (changed != 1) return DatabaseCommand.Initialization;
        await transaction.CommitAsync();
        return 0;
    }

    private static async Task CreateDatabase(NpgsqlConnectionStringBuilder target)
    {
        var maintenance = new NpgsqlConnectionStringBuilder(target.ConnectionString) { Database = "postgres" };
        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        // CREATE DATABASE cannot parameterize identifiers or run inside a transaction.
        using var builder = new NpgsqlCommandBuilder();
        var name = builder.QuoteIdentifier(target.Database!);
        await using var create = new NpgsqlCommand("CREATE DATABASE " + name, connection);
        try { await create.ExecuteNonQueryAsync(); }
        catch (PostgresException ex) when (ex.SqlState == "42P04") { /* Claim checks the racing database. */ }
    }

    private static async Task<int> Claim(NpgsqlConnection connection, Guid id)
    {
        await using var probe = new NpgsqlCommand(
            "SELECT to_regclass('public.hydra_installation') IS NOT NULL", connection);
        if (await probe.ExecuteScalarAsync() is true)
        {
            await using var check = new NpgsqlCommand(
                "SELECT completed FROM public.hydra_installation WHERE id = @id", connection);
            check.Parameters.AddWithValue("id", id);
            return await check.ExecuteScalarAsync() switch
            {
                true => 0, false => -1, _ => DatabaseCommand.NotEmpty
            };
        }

        // Recheck the actual target immediately before claiming it, even after a successful wizard probe.
        await using var objects = new NpgsqlCommand("""
            SELECT EXISTS (
                SELECT FROM pg_catalog.pg_namespace n
                WHERE n.nspname NOT LIKE 'pg_%' AND n.nspname <> 'information_schema'
                AND (n.nspname <> 'public'
                     OR EXISTS (SELECT FROM pg_catalog.pg_class WHERE relnamespace = n.oid)
                     OR EXISTS (SELECT FROM pg_catalog.pg_proc WHERE pronamespace = n.oid)
                     OR EXISTS (SELECT FROM pg_catalog.pg_type WHERE typnamespace = n.oid)))
            """, connection);
        if (await objects.ExecuteScalarAsync() is true) return DatabaseCommand.NotEmpty;
        await using var claim = new NpgsqlCommand("""
            CREATE TABLE public.hydra_installation (id uuid PRIMARY KEY, completed boolean NOT NULL DEFAULT false);
            INSERT INTO public.hydra_installation(id) VALUES (@id);
            """, connection);
        claim.Parameters.AddWithValue("id", id);
        await claim.ExecuteNonQueryAsync();
        return -1;
    }
}
