using Swashbuckle.AspNetCore.Swagger;

namespace Hydra.IntegrationTests.Infrastructure;

public class SwaggerTests(PostgresFixture postgres) : ApiTest(postgres)
{
    [Fact]
    public Task Generated_document_references_the_bearer_scheme() =>
        WithServiceAsync<ISwaggerProvider>(provider =>
        {
            var document = provider.GetSwagger("v1");
            document.Paths.ShouldNotBeEmpty();
            var scheme = document.Components!.SecuritySchemes!["Bearer"];
            scheme.Name.ShouldBe("Authorization");
            document.Security!.SelectMany(requirement => requirement.Keys)
                .ShouldContain(reference => reference.Reference.Id == "Bearer");
            return Task.CompletedTask;
        });
}
