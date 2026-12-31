using Hydra.Kernel.Enums;

namespace Hydra.Order.Core.Models.Settings;

public class AmountOptions
{
    public bool Enabled { get; set; } = true;
    public decimal? MinimumAmount { get; set; }
    public decimal? MaximumAmount { get; set; }
    public decimal[]? Presets { get; set; }

    // Validate dormant preferences too, without depending on live gateway availability.
    public bool Valid(CurrencyType unit) => Resolve(unit, true, true).Enabled;

    // Resolve shop-specific defaults before exposing any amounts to customers.
    public AmountPolicy Resolve(CurrencyType unit, bool available, bool validateOnly = false)
    {
        var toman = unit == CurrencyType.Toman;
        var min = MinimumAmount ?? (toman ? 50000m : 0.01m);
        var max = MaximumAmount ?? (toman ? 50000000m : 1000m);
        decimal[] defaults = toman ? [250000,500000,1000000,2000000,5000000,10000000] : [5,10,25,50,100,200];
        var policy = new AmountPolicy((validateOnly || Enabled) && available && unit != CurrencyType.None, min, max, toman ? 0 : 2, []);
        var presets = (Presets ?? defaults).Where(policy.Accepts).Distinct().Order().ToArray();
        if (!policy.Accepts(min) || !policy.Accepts(max) || (Presets != null && presets.Length != Presets.Length))
            return policy with { Enabled = false };
        return policy with { Presets = presets };
    }
}
