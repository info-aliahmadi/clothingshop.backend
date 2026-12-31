using System.Text.Json;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Infrastructure.Data;
using Hydra.Kernel.Setting.Domain;
using Hydra.Web.Installation;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Hydra.IntegrationTests.Infrastructure;

[Collection(nameof(PostgresFixture))]
public class InstallationTests(PostgresFixture postgres)
{
    private static InstallRequest Request(string connection, bool create) => new(Guid.NewGuid(),
        JsonSerializer.Serialize(new
        {
            ConnectionStrings = new { DefaultConnection = connection },
            GeneralSetting = new { ShopSetting = new { Domain = "example.org", Name = "Example", DefaultCurrency = "USD" } },
            Wallet = new { Enabled = false }, Authentication = new { Payment = new { Provider = "" } }
        }),
        JsonSerializer.Serialize(new
        {
            CreateIfMissing = create, Administrator = new { Name = "Owner", Email = "owner@example.org", Phone = "" },
            Variants = new { Types = new[] { new { Key = "shoe_size", DisplayName = "Shoe size", DisplayOrder = 0,
                IsEnabled = true, IsVariant = true, Filterable = true, DisplayType = 2, Values = new[] {"37","38"} } } }
        }), Guid.NewGuid().ToString("N") + "A1!");

    private static ApplicationDbContext Context(string connection) => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseNpgsql(connection).UseSnakeCaseNamingConvention().Options);

    [Fact]
    public async Task CreatesMigratesAndSeedsOnce()
    {
        var connection = postgres.NewDatabase();
        var request = Request(connection, true);
        (await DatabaseCommand.ExecuteAsync(Request(connection, false))).ShouldBe(DatabaseCommand.Missing);
        (await DatabaseCommand.ExecuteAsync(request)).ShouldBe(0);
        (await DatabaseCommand.ExecuteAsync(request)).ShouldBe(0);
        (await DatabaseCommand.ExecuteAsync(Request(connection, true))).ShouldBe(DatabaseCommand.NotEmpty);
        await using var db = Context(connection);
        (await db.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
        (await db.Users.SingleAsync()).Email.ShouldBe("owner@example.org");
        (await db.UserRoles.CountAsync()).ShouldBe(1);
        (await db.Set<ProductAttributeType>().SingleAsync(t=>t.IsEnabled)).Key.ShouldBe("shoe_size");
        (await db.Set<ProductAttribute>().CountAsync()).ShouldBe(2);
        var settings = await db.Set<SiteSetting>().ToDictionaryAsync(s=>s.Key);
        settings["Settings.Shop"].Value.ShouldContain("example.org");
        settings["Settings.Wallet"].Value.ShouldContain("false");
        settings.ContainsKey("Settings.Smtp").ShouldBeTrue();
    }

    [Fact]
    public async Task RejectsUnrelatedTablesAndRollsBackFailedAccount()
    {
        var connection = postgres.NewDatabase();
        var request = Request(connection,true);
        (await DatabaseCommand.ExecuteAsync(request with { Password = "short" })).ShouldBe(DatabaseCommand.Administrator);
        await using var db = Context(connection);
        (await db.Users.AnyAsync()).ShouldBeFalse();
        (await db.Set<ProductAttributeType>().AnyAsync(t=>t.Key=="shoe_size")).ShouldBeFalse();
        (await DatabaseCommand.ExecuteAsync(request)).ShouldBe(0);
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE public.unrelated(id int)");
        (await DatabaseCommand.ExecuteAsync(Request(connection,false))).ShouldBe(DatabaseCommand.NotEmpty);
    }
}
