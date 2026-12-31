using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;
using Hydra.Order.Core.Models.Settings;
using Hydra.Order.Core.Interfaces.Settings;
namespace Hydra.Order.Api.Services.Settings;

public sealed class GiftWrapSettingService(ISettingService settings)
    : FeatureSettingService<GiftWrapOptions>(settings, Definition), IGiftWrapSettingService
{
    public const string GiftWrapSettingKey = "Settings.GiftWrap";
    public static readonly SettingDefinition<GiftWrapOptions> Definition = new(
        GiftWrapSettingKey, "OrderSetting:GiftWrapSetting", SettingStorage.Database,
        Validate: value => value.Amount >= 0);
}
