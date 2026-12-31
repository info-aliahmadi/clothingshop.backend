using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Service;
using static Hydra.ArchitectureTests.HydraProjects;

namespace Hydra.ArchitectureTests;

public class SettingArchitectureTests
{
    [Fact]
    public void FeatureSettingsUseTheSharedServiceAndUniqueKeys()
    {
        var services = Apis.Append("Hydra.Infrastructure").SelectMany(name => Load(name).GetTypes())
            .Where(type => type.BaseType?.IsGenericType == true &&
                type.BaseType.GetGenericTypeDefinition() == typeof(FeatureSettingService<>)).ToArray();
        services.Length.ShouldBeGreaterThanOrEqualTo(7);
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var service in services)
        {
            var options = service.BaseType!.GetGenericArguments().Single();
            options.Name.EndsWith("Options").ShouldBeTrue();
            var feature = options.Name[..^"Options".Length];
            service.Name.ShouldBe(feature + "SettingService");
            service.GetInterfaces().ShouldContain(i => i.Name == "I" + service.Name);
            service.GetConstructors().Single().GetParameters().ShouldContain(p => p.ParameterType == typeof(ISettingService));
            var key = (string)service.GetField(feature + "SettingKey")!.GetRawConstantValue()!;
            key.ShouldStartWith("Settings.");
            keys.Add(key).ShouldBeTrue();
        }
    }
}
