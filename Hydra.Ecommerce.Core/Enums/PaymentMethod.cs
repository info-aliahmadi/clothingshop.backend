namespace Hydra.Ecommerce.Core.Enums;

// Persisted values are also used by the storefront. The former PayPal value (1) stays reserved.
public enum PaymentMethod : byte
{
    Online = 0,
    BankTransfer = 2,
    CashOnDelivery = 3
}
