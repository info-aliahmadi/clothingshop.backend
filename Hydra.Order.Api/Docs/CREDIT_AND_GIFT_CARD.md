# Gift Card & Credit — Order module

Three money products:

1. **Order** — cart checkout: pay with gateway, store credit, or mix (credit + gateway remainder).
2. **Credit** — wallet top-up via direct payment **or** redeem gift card; spend via CreateOrder.
3. **Gift card** — buy code via direct payment only (never applied directly to an order).

## Order payment (credit | purchase | mix)

| Mode | `StoreCreditAmount` | Gateway charge |
|------|---------------------|----------------|
| Purchase only | 0 | `FinalPrice` |
| Credit only | = `FinalPrice` | 0 → Paid immediately |
| Mix | `0 < credit < FinalPrice` | `FinalPrice − credit` |

Ledger: **Reserve** on create → **Capture** on paid (or immediately if credit-only) → **Release** on cancel/expiry.

`FinalPrice` stays the pre-credit order total. `Order.StoreCreditAmount` is the tender. COD cannot combine with credit.

## APIs

| Product | Routes |
|---------|--------|
| GiftCard | `POST /GiftCard/Purchase`, `POST /GiftCard/ConfirmPurchase`, `GET /GiftCard/GetMyPurchasedById`, `GET /GiftCard/GetMyList` |
| Credit | `GET /Credit/GetBalance`, `GET /Credit/GetTransactions`, `POST /Credit/CreateTopUp`, `POST /Credit/ConfirmTopUp`, `POST /Credit/RedeemGiftCard` |
| Order | `CreateOrder` accepts `storeCreditAmount` |

## Amounts

Wallet and gift card limits come from `Wallet.TopUp` and `GiftCard` in the shop currency.
