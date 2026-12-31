using Hydra.Kernel.Setting.Models;

namespace Hydra.Kernel.Setting.Interface;

public interface IShopSettingService : IFeatureSettingService<ShopOptions> { string ResetCurrency { get; } }
