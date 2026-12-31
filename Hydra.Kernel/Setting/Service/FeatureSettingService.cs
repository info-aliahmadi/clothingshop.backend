using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;

namespace Hydra.Kernel.Setting.Service;

public abstract class FeatureSettingService<T>(ISettingService settings, SettingDefinition<T> definition)
    : IFeatureSettingService<T>, ISettingInitializer where T : class
{
    async Task ISettingInitializer.InitializeAsync(CancellationToken token) => await GetAsync(token);
    // Dashboard edits can return the snapshot revision to prevent overwriting another save.
    public SettingSnapshot<T> Snapshot => settings.Read(definition);
    public virtual T Current => settings.Get(definition);
    public Task<T> GetAsync(CancellationToken token = default) => settings.GetAsync(definition, token);
    public virtual Task<Result> SaveAsync(T options, CancellationToken token = default, string? revision = null) =>
        settings.SaveAsync(definition, options, revision, token);
    public Task<Result> ResetAsync(CancellationToken token = default, string? revision = null) =>
        settings.ResetAsync(definition, revision, token);
}
