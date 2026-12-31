namespace Hydra.Order.Core.Interfaces.Paypal;

public sealed record PayPalOrder(string Id, string ApprovalUrl);
/// <summary>Expected values from the local ledger, independent of the browser return parameters.</summary>
public sealed record PayPalPayment(string Id, string Reference, decimal Amount, string Currency);

public sealed class PayPalDeclinedException() : Exception("PayPal declined the payment.");

/// <summary>PayPal checkout operations used by the order payment workflow.</summary>
public interface IPaypalClientService
{
    Task<PayPalOrder> CreateOrderAsync(decimal amount, string currency, string reference);
    /// <summary>Returns a receipt for a completed capture, or null for an approved order awaiting capture.</summary>
    Task<string?> GetCompletedCaptureAsync(PayPalPayment expected);
    /// <summary>Reuses the remote order’s capture key on retry and returns the verified receipt.</summary>
    Task<string> CaptureOrderAsync(PayPalPayment expected);
}
