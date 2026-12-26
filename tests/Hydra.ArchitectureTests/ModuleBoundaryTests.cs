using static Hydra.ArchitectureTests.HydraProjects;

namespace Hydra.ArchitectureTests;

public class ModuleBoundaryTests
{
    public static IEnumerable<object[]> CoreNames =>
        References.Keys.Where(IsCore).Order().Select(name => new object[] { name });

    [Theory]
    [MemberData(nameof(CoreNames))]
    public void Core_DoesNotDependOnApiModulesOrWebHost(string core)
    {
        var references = Load(core).GetReferencedAssemblies();

        references.Select(a => a.Name!).Where(name => name == "Hydra.Web" ||
            (name.StartsWith("Hydra.") && IsApi(name))).ShouldBeEmpty(core);
    }
}
