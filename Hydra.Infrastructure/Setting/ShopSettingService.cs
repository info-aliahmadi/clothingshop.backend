using Hydra.Kernel.Enums;
using Hydra.Kernel.Setting.Enum;
using Hydra.Kernel.Setting.Interface;
using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Setting.Service;
using System.Text.Json.Nodes;

namespace Hydra.Infrastructure.Setting;

public sealed class ShopSettingService(ISettingService settings)
    : FeatureSettingService<ShopOptions>(settings, Definition), IShopSettingService
{
    public string ResetCurrency => settings.Defaults(Definition).DefaultCurrency;
    public const string ShopSettingKey = "Settings.Shop";
    public static readonly SettingDefinition<ShopOptions> Definition = new(
        ShopSettingKey, "GeneralSetting:ShopSetting", SettingStorage.Database,
        Validate: value => !string.IsNullOrWhiteSpace(value.Name) && Uri.CheckHostName(value.Domain) == UriHostNameType.Dns &&
            value.DefaultCountryId > 0 && value.Unit != CurrencyType.None && Enum.IsDefined(value.DefaultLanguage) &&
            Enum.IsDefined(value.DefaultMeasure) && Enum.IsDefined(value.DefaultTheme),
        LegacyPaths: new Dictionary<string, string>
        {
            [nameof(ShopOptions.DefaultCurrency)] = "Authentication:Payment:Currency",
            [nameof(ShopOptions.Name)] = "Catalog:Name"
        },
        Upgrade: UpgradeName);

    private static void UpgradeName(JsonObject payload)
    {
        if (payload.ContainsKey(nameof(ShopOptions.Name))) return;
        var preferred = Enum.TryParse<LanguageType>(payload["DefaultLanguage"]?.ToString(), out var language)
            ? language switch { LanguageType.Persian => "NameFa", LanguageType.Arabic => "NameAr", _ => "NameEn" }
            : "NameEn";
        foreach (var key in new[] { preferred, "NameEn", "NameFa", "NameAr" })
        {
            if (payload[key] is not JsonValue value || !value.TryGetValue<string>(out var name) ||
                string.IsNullOrWhiteSpace(name)) continue;
            payload["Name"] = name;
            return;
        }
    }
}
