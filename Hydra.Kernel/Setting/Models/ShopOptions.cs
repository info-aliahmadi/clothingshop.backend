using Hydra.Kernel.Enums;
using System.Text.Json.Serialization;

namespace Hydra.Kernel.Setting.Models;

public sealed class ShopOptions
{
    public string Name { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty;
    public string DefaultCurrency { get; set; } = string.Empty;
    public LanguageType DefaultLanguage { get; set; }
    public int DefaultCountryId { get; set; }
    public MeasureType DefaultMeasure { get; set; }
    public ThemeType DefaultTheme { get; set; }

    [JsonIgnore]
    public CurrencyType Unit => ShopCurrencies.Unit(DefaultCurrency);
}
