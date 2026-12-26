using Hydra.Kernel;
using Microsoft.Extensions.Configuration;

namespace Hydra.Ai.Api.Services;

public sealed class CatalogContext(IConfiguration configuration)
{
    public string Name { get; } = configuration["Catalog:Name"] ?? DefaultSetting.SHOP_NAME_EN;
    public string PersianName { get; } = configuration["Catalog:PersianName"] ?? DefaultSetting.SHOP_NAME_FA;
    public string Guidance { get; } = configuration["Catalog:Guidance"] ??
        "For apparel, use available size, fit, fabric, care, style and occasion details. Never infer missing measurements.";
    public string LifestyleScene { get; } = configuration["Catalog:LifestyleScene"] ??
        "Use natural window light, a neutral background and realistic shadows. For clothing, use a hanger or a flat lay.";

    public string Introduction => $"Store: {Name} ({PersianName}). {Guidance}";
}
