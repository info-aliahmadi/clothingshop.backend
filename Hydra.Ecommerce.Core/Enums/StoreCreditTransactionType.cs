namespace Hydra.Ecommerce.Core.Enums
{
    /// <summary>
    /// Ledger entry kinds. Amounts are always stored positive;
    /// the type determines how balances change.
    /// </summary>
    public enum StoreCreditTransactionType
    {
        /// <summary>Direct payment top-up (Available ↑).</summary>
        TopUp = 1,

        /// <summary>Gift card redeemed into wallet (Available ↑).</summary>
        GiftCardRedeem = 2,

        /// <summary>Approved order return credited to wallet (Available ↑).</summary>
        OrderReturnCredit = 3,

        /// <summary>Held for an unpaid order (Available ↓, Reserved ↑).</summary>
        Reserve = 10,

        /// <summary>Finalize spend after order paid (Reserved ↓).</summary>
        Capture = 11,

        /// <summary>Return reserved credit when order cancelled/expired (Available ↑, Reserved ↓).</summary>
        Release = 12,

        /// <summary>Held for a pending cash withdrawal (Available ↓, Reserved ↑).</summary>
        WithdrawReserve = 20,

        /// <summary>Finalize withdrawal after admin paid out (Reserved ↓).</summary>
        WithdrawCapture = 21,

        /// <summary>Release withdrawal hold when rejected (Available ↑, Reserved ↓).</summary>
        WithdrawRelease = 22,
    }
}

