using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Setting.Domain;
using Hydra.Kernel.Setting.Models;

namespace Hydra.Kernel.Setting.Interface;

public interface ISettingService
{
    T Defaults<T>(SettingDefinition<T> definition) where T : class;
    T Get<T>(SettingDefinition<T> definition) where T : class;
    Task<T> GetAsync<T>(SettingDefinition<T> definition, CancellationToken token = default) where T : class;
    SettingSnapshot<T> Read<T>(SettingDefinition<T> definition) where T : class;
    Task<Result> SaveAsync<T>(SettingDefinition<T> definition, T options, string? revision = null,
        CancellationToken token = default) where T : class;
    Task<Result> ResetAsync<T>(SettingDefinition<T> definition, string? revision = null,
        CancellationToken token = default) where T : class;

    // Compatibility for scalar CMS, CRM, AI and backup records during their migration.
    List<SiteSetting> GetAll();
    SiteSetting? GetById(int id);
    SiteSetting? GetByKey(string key);
    SiteSetting AddOrUpdate(SiteSetting siteSetting);
    Result DeleteById(int id);
    Result DeleteByKey(string key);
}
