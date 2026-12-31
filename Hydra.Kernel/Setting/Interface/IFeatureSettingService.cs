using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Kernel.Setting.Interface;

public interface IFeatureSettingService<T> where T : class
{
    SettingSnapshot<T> Snapshot { get; }
    T Current { get; }
    Task<T> GetAsync(CancellationToken token = default);
    Task<Result> SaveAsync(T options, CancellationToken token = default, string? revision = null);
    Task<Result> ResetAsync(CancellationToken token = default, string? revision = null);
}
