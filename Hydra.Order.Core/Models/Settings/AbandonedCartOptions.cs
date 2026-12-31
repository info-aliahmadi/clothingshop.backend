namespace Hydra.Order.Core.Models.Settings;

public sealed class AbandonedCartOptions
{
    public bool Enabled { get; set; } = true;
    public int DelayHours { get; set; }
    public int MaximumReminders { get; set; }
    public int ReminderIntervalHours { get; set; }
}
