using Hydra.Kernel;
using Microsoft.Extensions.Configuration;

namespace Hydra.Ai.Api.Services;

public sealed class CatalogContext(IConfiguration configuration, Hydra.Kernel.Setting.Interface.IShopSettingService shop)
{
    public string Name { get; } = shop.Current.Name;
    public string Guidance { get; } = configuration["Catalog:Guidance"] ??
        "For apparel, use available size, fit, fabric, care, style and occasion details. Never infer missing measurements.";
    public string LifestyleScene { get; } = configuration["Catalog:LifestyleScene"] ??
        "Use natural window light, a neutral background and realistic shadows. For clothing, use a hanger or a flat lay.";

    public string Introduction => $"Store: {Name}. {Guidance}";
}
