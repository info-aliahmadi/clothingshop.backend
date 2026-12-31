namespace Hydra.Order.Core.Models.Settings;

// Only this selection is persisted. A null provider explicitly disables new online payments.
public sealed class PaymentOptions
{
    public string? Provider { get; set; }
}
