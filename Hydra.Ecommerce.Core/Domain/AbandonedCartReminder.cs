using Hydra.Auth.Domain;
using Hydra.Kernel.Data;

namespace Hydra.Ecommerce.Core.Domain;

/// <summary>
/// Tracks abandoned-cart recovery reminders for a logged-in user.
/// One row per user; resets when their cart changes after the last send.
/// </summary>
public class AbandonedCartReminder : BaseEntity<int>
{
    public int UserId { get; set; }

    public virtual User User { get; set; } = null!;

    /// <summary>
    /// Snapshot of MAX(ShoppingCartItem.UpdatedOnUtc) when the last reminder was sent.
    /// If the cart is updated after this, ReminderCount resets for a new cycle.
    /// </summary>
    public DateTime LastCartUpdatedOnUtc { get; set; }

    public int ReminderCount { get; set; }

    public DateTime LastSentOnUtc { get; set; }
}
