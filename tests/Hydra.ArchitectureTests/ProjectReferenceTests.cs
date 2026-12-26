using static Hydra.ArchitectureTests.HydraProjects;

namespace Hydra.ArchitectureTests;

public class ProjectReferenceTests
{
    [Fact]
    public void Solution_IncludesAllProductionProjects()
    {
        Apis.ShouldNotBeEmpty();
        References.Keys.Where(IsCore).ShouldNotBeEmpty();
        References.Keys.Except(SolutionProjects).ShouldBeEmpty();
    }

    [Fact]
    public void Web_DirectlyReferencesEveryApiForDiscovery() =>
        Apis.Except(References["Hydra.Web"]).ShouldBeEmpty();

    [Fact]
    public void Kernel_HasNoProjectDependencies() =>
        References["Hydra.Kernel"].ShouldBeEmpty();

    [Fact]
    public void ProductionProjects_DoNotReferenceTestsOrTools() =>
        Edges.Where(e => !References.ContainsKey(e.To)).ShouldBeEmpty();

    [Fact]
    public void Web_IsOnlyACompositionRoot() =>
        Edges.Where(e => e.To == "Hydra.Web").ShouldBeEmpty();

    [Fact]
    public void CoreProjects_DoNotReferenceApis() =>
        Edges.Where(e => IsCore(e.From) && IsApi(e.To)).ShouldBeEmpty();

    [Fact]
    public void Infrastructure_DoesNotDependOnFeatureApisOrNewFeatureCores() =>
        References["Hydra.Infrastructure"]
            .Where(name => name is not ("Hydra.Auth.Core" or "Hydra.Kernel")).ShouldBeEmpty();

    [Fact]
    public void CoreProjects_DoNotAddDirectInfrastructureDependencies() =>
        Edges.Where(e => IsCore(e.From) && e.To == "Hydra.Infrastructure"
            && e.From != "Hydra.FileStorage.Core").ShouldBeEmpty();

    [Fact]
    public void ApiProjects_DoNotAddDirectDependenciesOnOtherApis() =>
        Edges.Where(e => IsApi(e.From) && IsApi(e.To)
            && e != ("Hydra.Ai.Api", "Hydra.Product.Api")).ShouldBeEmpty();
}
