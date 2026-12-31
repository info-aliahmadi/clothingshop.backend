using System.Text;
using System.Text.Json;
using Hydra.Auth.Service;
using Hydra.Infrastructure.Data;
using Hydra.Infrastructure.ModuleExtension;
using Hydra.Infrastructure.Notification;
using Hydra.Infrastructure.Security;
using Hydra.Infrastructure.ServiceRegistrar;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Hydra.Web.Installation;

public sealed record InstallRequest(Guid InstallationId, string Backend, string Seed, string Password);
internal sealed record Seed(bool CreateIfMissing, Owner Administrator, VariantPlan Variants);
internal sealed record Owner(string Name, string Email, string? Phone);
internal sealed record VariantPlan(Option[] Types);
internal sealed record Option(string Key, string DisplayName, int DisplayOrder, bool IsEnabled,
    bool IsVariant, bool Filterable, int DisplayType, string[] Values, Dictionary<string,string>? Colors);

public static class DatabaseCommand
{
    // Only numeric outcomes cross the process boundary. Exceptions may contain SQL or credentials.
    public const int Invalid = 10, NotEmpty = 11, Busy = 12, Missing = 13, Access = 14,
        Migration = 15, Administrator = 16, Initialization = 17;

    public static async Task<int> RunAsync()
    {
        if (!Console.IsInputRedirected) return Invalid;
        try
        {
            var request = await JsonSerializer.DeserializeAsync<InstallRequest>(Console.OpenStandardInput());
            return request == null ? Invalid : await ExecuteAsync(request);
        }
        catch (Exception) { return Initialization; }
    }

    public static async Task<int> ExecuteAsync(InstallRequest request)
    {
        if (request.InstallationId == Guid.Empty || string.IsNullOrWhiteSpace(request.Password)) return Invalid;
        var seed = JsonSerializer.Deserialize<Seed>(request.Seed);
        if (seed?.Administrator == null || seed.Variants?.Types == null) return Invalid;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(request.Backend));
        var input = new ConfigurationBuilder().AddJsonStream(stream).Build();
        // Never fall back to a live deployment connection if the package is incomplete.
        var raw = input.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(raw)) return Invalid;
        var target = new NpgsqlConnectionStringBuilder(raw) { Pooling = false, Enlist = false };
        if (string.IsNullOrWhiteSpace(target.Database) || target.Database is "postgres" or "template0" or "template1"
            || Encoding.UTF8.GetByteCount(target.Database) > 63) return Invalid;

        var config = new ConfigurationBuilder().SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json").AddConfiguration(input).Build();
        await using var provider = Services(config, target.ConnectionString);
        await using var scope = provider.CreateAsyncScope();
        try
        {
            return await DatabaseInstallation.Apply(scope.ServiceProvider, target, request, seed);
        }
        catch (PostgresException ex) when (ex.SqlState == "3D000") { return Missing; }
        catch (NpgsqlException) { return Access; }
    }

    private static ServiceProvider Services(IConfiguration config, string connection)
    {
        var services = new ServiceCollection();
        services.AddSingleton(config);
        services.AddLogging();
        services.AddLocalization();
        var protection = services.AddDataProtection();
        if (config["DataProtection:ApplicationName"] is { Length: > 0 } name) protection.SetApplicationName(name);
        if (config["DataProtection:KeyDirectory"] is { Length: > 0 } directory)
            protection.PersistKeysToFileSystem(new DirectoryInfo(directory));
        // A scoped context keeps Identity, feature settings and catalog writes in one transaction.
        services.AddDbContext<ApplicationDbContext>(o => o.UseNpgsql(connection).UseSnakeCaseNamingConvention());
        services.AddServices();
        services.AddNotificationConfig(config);
        services.AddIdentityConfig(config);
        services.AddModulesService(config);
        services.AddScoped<InitialAdministrator>();
        return services.BuildServiceProvider();
    }
}
