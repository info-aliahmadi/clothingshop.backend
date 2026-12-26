namespace Hydra.Ecommerce.Core.Enums;

/// <summary>
/// Why a <see cref="Domain.Payment"/> row exists (gateway ledger purpose).
/// </summary>
public enum PaymentPurpose : byte
{
    Order = 1,
    CreditTopUp = 2,
    GiftCardPurchase = 3,
}
