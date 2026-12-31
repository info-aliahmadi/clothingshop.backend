using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Setting.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hydra.Infrastructure.Setting;

public sealed partial class SettingService
{
    // Older modules still own individual scalar rows. They cannot bypass typed storage policies.
    private void EnsureLegacy(string key)
    {
        if (Reserved(key) || key.StartsWith("Settings.", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(text["SettingConfigurationOnly"]);
    }

    public SiteSetting AddOrUpdate(SiteSetting siteSetting)
    {
        EnsureLegacy(siteSetting.Key);
        var row = db.Set<SiteSetting>().FirstOrDefault(x => x.Key == siteSetting.Key);
        if (row == null)
        {
            row = new SiteSetting { Key = siteSetting.Key };
            db.Add(row);
        }
        row.Value = siteSetting.Value;
        row.ValueType = siteSetting.ValueType;
        db.SaveChanges();
        cache = null;
        return row;
    }

    public Result DeleteById(int id) => Delete(GetById(id));
    public Result DeleteByKey(string key) => Delete(GetByKey(key));

    private Result Delete(SiteSetting? row)
    {
        if (row == null) return new() { Status = ResultStatusEnum.NotFound, Message = text["SettingRowNotFound"] };
        EnsureLegacy(row.Key);
        Rows.Where(x => x.Id == row.Id).ExecuteDelete();
        cache = null;
        return new();
    }
}
