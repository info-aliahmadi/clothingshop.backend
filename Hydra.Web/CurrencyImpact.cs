using Hydra.Ecommerce.Core.Domain;
using Hydra.Kernel.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Setting.Interface;
using Hydra.Order.Core.Interfaces.Settings;
using Microsoft.EntityFrameworkCore;

internal static class CurrencyImpact
{
    // Count affected records without exposing balances or rewriting historical transactions.
    public static async Task<Result<object>> Read(string? currency, IShopSettingService shop, IQueryRepository db,
        IShippingSettingService shipping, IGiftWrapSettingService wrapping, CancellationToken token)
    {
        var target = currency ?? shop.ResetCurrency;
        var unit = ShopCurrencies.Unit(target);
        if (unit == CurrencyType.None) return new() { Status = ResultStatusEnum.InvalidValidation };
        var products = await db.Table<Product>().CountAsync(p => !p.Deleted && p.CurrencyType != unit, token);
        var wallets = await db.Table<StoreCreditAccount>().CountAsync(a => a.CurrencyType != unit &&
            (a.AvailableBalance != 0 || a.ReservedBalance != 0), token);
        var cards = await db.Table<GiftCard>().CountAsync(c => c.CurrencyType != unit && c.RemainingValue > 0, token);
        var gift = wrapping.Snapshot.Value;
        return new() { Data = new
        {
            Target = target, Products = products, Wallets = wallets, Cards = cards,
            Shipping = shipping.Snapshot.Value?.Currency != target,
            Wrapping = gift is { Enabled: true } && gift.Currency != target
        }};
    }
}
