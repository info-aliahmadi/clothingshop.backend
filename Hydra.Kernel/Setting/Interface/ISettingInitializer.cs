namespace Hydra.Kernel.Setting.Interface;

// Each module registers only the settings that can be initialized after database migration.
public interface ISettingInitializer
{
    Task InitializeAsync(CancellationToken token);
}
