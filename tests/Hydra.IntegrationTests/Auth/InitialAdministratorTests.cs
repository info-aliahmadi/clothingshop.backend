using System.Net;
using Hydra.IntegrationTests.Infrastructure;
using Hydra.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Hydra.IntegrationTests.Auth;

public class InitialAdministratorTests(PostgresFixture postgres) : ApiTest(postgres)
{
    [Fact]
    public async Task OnlyLocalBootstrapCanCreateTheFirstAdministrator()
    {
        using var response = await Client.GetAsync("/Auth/initialize");
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await WithDatabaseAsync(async db =>
        {
            var config = new ConfigurationBuilder().AddJsonFile("appsettings.json").Build();
            var password = Guid.NewGuid().ToString("N") + "A1!";
            Task<bool> Create(string email) => InitializeAdminCommand.CreateAsync(config,
                db.Database.GetConnectionString()!, "Owner", email, null, password);
            (await Create("owner@example.com")).ShouldBeTrue();
            (await Create("second@example.com")).ShouldBeFalse();
            var user = await db.Users.SingleAsync();
            user.Email.ShouldBe("owner@example.com");
            user.PasswordHash.ShouldNotBeNullOrEmpty();
            user.PasswordHash.ShouldNotBe(password);
            var membership = await db.UserRoles.SingleAsync();
            membership.UserId.ShouldBe(user.Id);
            (await db.Roles.SingleAsync(r => r.Id == membership.RoleId)).Name.ShouldBe("SUPERADMIN");
        });
    }
}
