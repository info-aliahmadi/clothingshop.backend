using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.Data;

namespace Hydra.Ecommerce.Core.Domain;

/// <summary>
/// Shared ZarinPal (gateway) payment ledger for orders, credit top-ups, and gift-card purchases.
/// </summary>
public class Payment : BaseEntity<int>
{
    public int UserId { get; set; }

    public virtual User User { get; set; } = null!;

    public PaymentPurpose Purpose { get; set; } = PaymentPurpose.Order;

    public virtual Order? Order { get; set; }

    public int? OrderId { get; set; }

    public virtual CreditTopUp? CreditTopUp { get; set; }

    public int? CreditTopUpId { get; set; }

    public virtual GiftCardPurchase? GiftCardPurchase { get; set; }

    public int? GiftCardPurchaseId { get; set; }

    public decimal Amount { get; set; }

    public string? TransactionTrackingCode { get; set; }

    public string? PaymentTrackingCode { get; set; }

    public DateTime? PaymentDateUtc { get; set; }

    public PaymentMethod? PaymentTypeId { get; set; }

    public PaymentStatus? Status { get; set; }

    public bool Deleted { get; set; } = false;

    public DateTime CreatedOnUtc { get; set; }

    public string? CardType { get; set; }

    public string? CardName { get; set; }

    public string? CardNumber { get; set; }

    public string? MaskedCreditCardNumber { get; set; }

    public string? CardCvv2 { get; set; }

    public string? CardExpirationMonth { get; set; }

    public string? CardExpirationYear { get; set; }
}
