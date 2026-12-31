namespace Hydra.Order.Core.Models.Settings;

public sealed class GiftWrapOptions
{
    public bool Enabled { get; set; }
    // Existing rates were denominated in tomans. A currency change requires a new quote.
    public string Currency { get; set; } = "IRT";
    public decimal Amount { get; set; }
}
