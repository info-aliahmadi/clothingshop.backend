using Hydra.Infrastructure.Setting;
using Hydra.Kernel.Setting.Interface;
using Microsoft.AspNetCore.DataProtection;
using Hydra.Auth.Service;
using System.Text.Json;
using Hydra.Auth.Domain;
using Hydra.Infrastructure.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hydra.Infrastructure.Security
{

    /// <summary>
    /// used in setup 
    /// </summary>
    public static class InitializeAdminCommand
    {
        public static async Task<int> RunAsync()
        {
            if (!Console.IsInputRedirected)
            {
                Console.Error.WriteLine("Provide the administrator details through redirected standard input.");
                return 1;
            }

            try
            {
                var builder = WebApplication.CreateBuilder(Array.Empty<string>());
                var connection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
                if (string.IsNullOrWhiteSpace(connection))
                    throw new InvalidOperationException("An explicit database connection is required.");
                using var input = await JsonDocument.ParseAsync(Console.OpenStandardInput());
                var data = input.RootElement;
                var created = await CreateAsync(builder.Configuration, connection,
                    data.GetProperty("Name").GetString(), data.GetProperty("Email").GetString(),
                    data.TryGetProperty("Phone", out var phone) ? phone.GetString() : null,
                    data.GetProperty("Password").GetString());
                if (created)
                {
                    Console.WriteLine("Initial administrator created.");
                    return 0;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Initialization error ({ex.GetType().Name}).");
            }
            Console.Error.WriteLine("Check the input, database connection, migrations and existing accounts.");
            return 1;
        }

        public static async Task<bool> CreateAsync(IConfiguration configuration, string connection,
            string? name, string? email, string? phone, string? password)
        {
            // A dedicated scope shares one transaction across both Identity stores.
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddLocalization();
            services.AddSingleton(configuration);
            services.AddScoped<ISettingService, SettingService>();
            services.AddSingleton<ISettingEncryptionService, SettingEncryptionService>();
            services.AddScoped<IShopSettingService, ShopSettingService>();
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(connection).UseSnakeCaseNamingConvention());
            services.AddIdentityConfig(configuration);
            await using var provider = services.BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(584398301)");
            var initializer = new InitialAdministrator(users, roles, scope.ServiceProvider.GetRequiredService<IShopSettingService>());
            if (!await initializer.CreateAsync(name, email, phone, password)) return false;
            await transaction.CommitAsync();
            return true;
        }
    }
}
