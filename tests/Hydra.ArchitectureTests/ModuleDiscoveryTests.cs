using System.Reflection;
using Hydra.Infrastructure.ModuleExtension;
using Microsoft.EntityFrameworkCore;
using static Hydra.ArchitectureTests.HydraProjects;

namespace Hydra.ArchitectureTests;

public class ModuleDiscoveryTests
{
    public static IEnumerable<object[]> ApiNames =>
        Apis.Order().Select(name => new object[] { name });

    [Theory]
    [MemberData(nameof(ApiNames))]
    public void Api_ProvidesModulesThatDiscoveryCanInstantiate(string api)
    {
        var modules = Load(api).GetTypes()
            .Where(t => t.IsClass && typeof(IModule).IsAssignableFrom(t)).ToArray();

        modules.ShouldNotBeEmpty(api);
        modules.Where(t => t.IsAbstract || t.ContainsGenericParameters ||
            t.GetConstructor(Type.EmptyTypes) == null).ShouldBeEmpty(api);
    }

    [Theory]
    [MemberData(nameof(ApiNames))]
    public void Api_DoesNotContainUndiscoveredEntityConfigurations(string api)
    {
        Load(api).GetTypes().Where(t => t.IsClass && t.GetInterfaces().Any(i =>
            i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEntityTypeConfiguration<>)))
            .ShouldBeEmpty(api);
    }

    [Theory]
    [MemberData(nameof(ApiNames))]
    public void EndpointHandlers_ExposeStaticMethods(string api)
    {
        const BindingFlags instanceMethods = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var handlers = Load(api).GetTypes()
            .Where(t => t.IsClass && t.Name.EndsWith("Handler", StringComparison.Ordinal)
                && t.Namespace?.Split('.').Last() is "Handler" or "Handlers").ToArray();
        handlers.ShouldNotBeEmpty(api);
        handlers.SelectMany(t => t.GetMethods(instanceMethods))
            .Select(m => $"{m.DeclaringType}.{m.Name}").ShouldBeEmpty(api);
    }
}
