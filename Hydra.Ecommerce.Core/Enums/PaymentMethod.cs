namespace Hydra.Ecommerce.Core.Enums;

public enum PaymentMethod : byte
{
    /// <summary>
    /// transfer by zarinpal
    /// </summary>
    CreditCard = 0,
    /// <summary>
    /// PayPal
    /// </summary>
    PayPal = 1,
    /// <summary>
    /// Card To card
    /// </summary>
    BankTransfer = 2,
    /// <summary>
    /// Cash On Delivery
    /// </summary>
    CashOnDelivery = 3,
}
