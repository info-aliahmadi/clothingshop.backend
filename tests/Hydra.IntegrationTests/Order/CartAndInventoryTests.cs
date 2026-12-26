using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.IntegrationTests.Infrastructure;
using Hydra.Inventory.Core.Interfaces;
using Hydra.Inventory.Core.Models;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Hydra.IntegrationTests.Order;

public class CartAndInventoryTests(PostgresFixture postgres) : ApiTest(postgres)
{
    private readonly ProductVariant variant = new()
    {
        SKU = "coat-red", SellPrice = 500,
        Product = new Hydra.Ecommerce.Core.Domain.Product
        {
            Name = "Coat", SKU = "coat", Slug = "coat", FullDescription = "Winter coat",
            TaxCategory = new TaxCategory { Name = "Clothing" }
        },
        ProductInventory = new ProductInventory { StockQuantity = 5, CreatedDatetime = DateTime.UtcNow }
    };

    [Fact]
    public async Task UpdateStock_RejectsOverdrawAndRecordsOnlySuccessfulSale()
    {
        await WithDatabaseAsync(async db =>
        {
            db.Add(variant);
            await db.SaveChangesAsync();
        });
        await WithServiceAsync<IVariantService>(async service =>
        {
            var sale = await service.UpdateStock(new StockAdjustmentModel
                { VariantId = variant.Id, Quantity = -3, TransactionType = TransactionType.Sale });
            sale.Succeeded.ShouldBeTrue(sale.Message);
        });
        await WithServiceAsync<IVariantService>(async service =>
        {
            var rejected = await service.UpdateStock(new StockAdjustmentModel
                { VariantId = variant.Id, Quantity = -3, TransactionType = TransactionType.Sale });
            rejected.Status.ShouldBe(ResultStatusEnum.InvalidValidation);
        });
        await WithDatabaseAsync(async db =>
        {
            var inventory = await db.Set<ProductInventory>().Include(i => i.InventoryTransactions)
                .SingleAsync(i => i.VariantId == variant.Id);
            inventory.StockQuantity.ShouldBe(2);
            inventory.InventoryTransactions.Single().StockQuantity.ShouldBe(-3);
        });
    }

    [Fact]
    public async Task Cart_MergesQuantitiesAndRemovesOnlyTheCurrentUsersCartLineAtZero()
    {
        var buyer = new User { UserName = "buyer" };
        var other = new User { UserName = "other" };
        await WithDatabaseAsync(async db =>
        {
            db.AddRange(variant, buyer, other);
            await db.SaveChangesAsync();
        });
        // Each cart mutation represents a separate HTTP request with its own EF scope.
        foreach (var (user, quantity) in new[] { (buyer, 2), (buyer, 1), (other, 4) })
        {
            await WithServiceAsync<IShoppingCartItemService>(async cart =>
            {
                var added = await cart.AddToCart(user.Id, new() { VariantId = variant.Id, Quantity = quantity });
                added.Succeeded.ShouldBeTrue(added.Message);
            });
        }
        await WithServiceAsync<IShoppingCartItemService>(async cart =>
        {
            (await cart.AddToWishlist(buyer.Id, variant.Id)).Succeeded.ShouldBeTrue();
        });
        await WithDatabaseAsync(async db =>
        {
            var line = await db.Set<ShoppingCartItem>().SingleAsync(i =>
                i.UserId == buyer.Id && i.ShoppingCartTypeId == ShoppingCartTypeEnum.ShoppingCart);
            line.Quantity.ShouldBe(3);
        });
        await WithServiceAsync<IShoppingCartItemService>(async cart =>
        {
            var removed = await cart.UpdateQuantity(buyer.Id, new() { VariantId = variant.Id, Quantity = 0 });
            removed.Succeeded.ShouldBeTrue(removed.Message);
        });
        await WithDatabaseAsync(async db =>
        {
            var remaining = await db.Set<ShoppingCartItem>().Where(i => i.ProductVariantId == variant.Id).ToListAsync();
            remaining.Count.ShouldBe(2);
            remaining.Single(i => i.UserId == buyer.Id).ShoppingCartTypeId.ShouldBe(ShoppingCartTypeEnum.Wishlist);
            remaining.Single(i => i.UserId == other.Id).Quantity.ShouldBe(4);
        });
    }
}
