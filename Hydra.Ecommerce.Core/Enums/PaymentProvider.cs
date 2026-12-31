namespace Hydra.Ecommerce.Core.Enums;

// Identifies the processor of an online attempt. Null means no provider was recorded.
public enum PaymentProvider : byte
{
    Zarinpal = 1,
    PayPal = 2
}
