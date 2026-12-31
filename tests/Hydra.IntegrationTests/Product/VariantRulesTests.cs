using Hydra.Ecommerce.Core.Domain;
using Hydra.IntegrationTests.Infrastructure;
using Hydra.Kernel.Interface;

namespace Hydra.IntegrationTests.Product;

public class VariantRulesTests(PostgresFixture postgres) : ApiTest(postgres)
{
    [Fact]
    public async Task OnlyOneEnabledValuePerSkuDimension()
    {
        var size = new ProductAttribute { Id = 89001, Key = "test-xl", DisplayName = "XL", AttributeType = 1 };
        var other = new ProductAttribute { Id = 89002, Key = "test-s", DisplayName = "Small", AttributeType = 1 };
        var material = new ProductAttribute { Id = 89003, Key = "test-linen", DisplayName = "Linen", AttributeType = 6 };
        await WithDatabaseAsync(async db =>
        {
            db.AddRange(size, other, material);
            await db.SaveChangesAsync();
        });
        await WithServiceAsync<IQueryRepository>(async query =>
        {
            (await VariantRules.ValidAsync(query, [[size.Id], [other.Id]])).ShouldBeTrue();
            (await VariantRules.ValidAsync(query, [[size.Id, other.Id]])).ShouldBeFalse();
            (await VariantRules.ValidAsync(query, [[material.Id]])).ShouldBeFalse();
            (await VariantRules.ValidAsync(query, [[int.MaxValue]])).ShouldBeFalse();
        });
    }
}
