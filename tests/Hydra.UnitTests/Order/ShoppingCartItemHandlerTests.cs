using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Api.Handler;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Models;
using Hydra.TestSupport.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;
using NSubstitute;

namespace Hydra.UnitTests.Order;

public class ShoppingCartItemHandlerTests
{
    private readonly IShoppingCartItemService service = Substitute.For<IShoppingCartItemService>();

    [Fact]
    public async Task GetMyCartItems_ForSignedInUser_ReturnsOnlyTheirCartResult()
    {
        var cart = new Result<List<ShoppingCartItemModel>>();
        service.GetByUserIdAndType(42, ShoppingCartTypeEnum.ShoppingCart).Returns(cart);

        var response = await ShoppingCartItemHandler.GetMyCartItems(TestUser.Create(42), service);

        response.ShouldBeOfType<Ok<Result<List<ShoppingCartItemModel>>>>().Value.ShouldBeSameAs(cart);
    }

    [Fact]
    public async Task GetMyWishlistItems_ForSignedInUser_RequestsTheirWishlist()
    {
        await ShoppingCartItemHandler.GetMyWishlistItems(TestUser.Create(17), service);

        await service.Received(1).GetByUserIdAndType(17, ShoppingCartTypeEnum.Wishlist);
    }

    [Fact]
    public async Task AddToCart_WithMultipleUnits_ForwardsVariantAndQuantityForSignedInUser()
    {
        var request = new AddToCartRequest { VariantId = 12, Quantity = 3 };

        await ShoppingCartItemHandler.AddToCart(TestUser.Create(31), service, request);

        await service.Received(1).AddToCart(31,
            Arg.Is<AddToCartRequest>(r => r.VariantId == 12 && r.Quantity == 3));
    }
}
