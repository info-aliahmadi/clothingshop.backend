using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;
using Hydra.Product.Core.Models.Settings;
using Hydra.Product.Core.Interfaces.Settings;
namespace Hydra.Product.Api.Services.Settings;

public sealed class ProductReviewSettingService(ISettingService settings)
    : FeatureSettingService<ProductReviewOptions>(settings, Definition), IProductReviewSettingService
{
    public const string ProductReviewSettingKey = "Settings.ProductReview";
    public static readonly SettingDefinition<ProductReviewOptions> Definition = new(
        ProductReviewSettingKey, "ProductSetting:ProductReviewSetting", SettingStorage.Database);
}
