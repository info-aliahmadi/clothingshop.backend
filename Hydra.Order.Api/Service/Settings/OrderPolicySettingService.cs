using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;
using Hydra.Order.Core.Models.Settings;
using Hydra.Order.Core.Interfaces.Settings;
namespace Hydra.Order.Api.Services.Settings;

public sealed class OrderPolicySettingService(ISettingService settings)
    : FeatureSettingService<OrderPolicyOptions>(settings, Definition), IOrderPolicySettingService
{
    public const string OrderPolicySettingKey = "Settings.OrderPolicy";
    public static readonly SettingDefinition<OrderPolicyOptions> Definition = new(
        OrderPolicySettingKey, "OrderSetting:OrderPolicySetting", SettingStorage.Database,
        Validate: value => value.UnpaidOrderExpiryMinutes > 0);
}
