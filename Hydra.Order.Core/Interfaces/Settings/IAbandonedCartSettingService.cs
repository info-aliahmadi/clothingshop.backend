using Hydra.Order.Core.Models.Settings;
using Hydra.Kernel.Setting.Interface;

namespace Hydra.Order.Core.Interfaces.Settings;

public interface IAbandonedCartSettingService : IFeatureSettingService<AbandonedCartOptions> { }
