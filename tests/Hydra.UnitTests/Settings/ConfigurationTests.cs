using Hydra.Infrastructure.Setting;
using Hydra.Kernel.Setting.Enum;

using Microsoft.Extensions.Configuration;

namespace Hydra.UnitTests.Settings;

public class ConfigurationTests
{
    [Theory]
    [InlineData(false, "USD")]
    [InlineData(true, "EUR")]
    public void LegacyOverrideSurvivesUntilReplacedByNewCurrencyPath(bool includeNewPath, string expected)
    {
        const string prefix = "GeneralSetting:ShopSetting:";
        var overrides = new Dictionary<string, string?> { ["Authentication:Payment:Currency"] = "USD" };
        if (includeNewPath) overrides[prefix + "DefaultCurrency"] = "EUR";
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [prefix + "Name"] = "Example",
            [prefix + "Domain"] = "shop.test", [prefix + "DefaultCurrency"] = "IRT", [prefix + "DefaultCountryId"] = "100",
            [prefix + "DefaultLanguage"] = "English", [prefix + "DefaultMeasure"] = "Number", [prefix + "DefaultTheme"] = "Light"
        }).AddInMemoryCollection(overrides).Build();

        // Configuration-only reads must work without any database or encryption provider.
        var settings = new SettingService(null!, config, null!, null!, null!);
        var shop = settings.Get(ShopSettingService.Definition with { Storage = SettingStorage.ConfigurationOnly });
        Assert.Equal(expected, shop.DefaultCurrency);
    }
}
