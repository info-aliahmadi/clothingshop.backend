using System.Net;
using System.Net.Http.Json;
using Hydra.Ecommerce.Core.Domain;
using Hydra.IntegrationTests.Infrastructure;
using Hydra.Kernel.GeneralModels;

namespace Hydra.IntegrationTests.Common;

public class SearchTests(PostgresFixture postgres) : ApiTest(postgres)
{
    [Theory]
    [InlineData("shirt", "coat")]
    [InlineData("jeans", "scarf")]
    public async Task PopularSearches_ExcludesUnsuccessfulTermsAndRanksByCount(string first, string second)
    {
        await WithDatabaseAsync(async db =>
        {
            db.AddRange(
                new SearchTerm { Keyword = second, Count = 2, LastResultCount = 1 },
                new SearchTerm { Keyword = first, Count = 5, LastResultCount = 3 },
                new SearchTerm { Keyword = "missing", Count = 10, LastResultCount = 0 });
            await db.SaveChangesAsync();
        });

        var result = await Client.GetFromJsonAsync<Result<List<string>>>("/Common/GetPopularSearchTerms");
        result!.Succeeded.ShouldBeTrue(result.Message);
        result.Data.ShouldBe(new[] { first, second });
    }

    [Fact]
    public async Task UserAddresses_AnonymousRequest_ReturnsUnauthorized()
    {
        using var response = await Client.GetAsync("/Common/GetUserAddresses");
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
