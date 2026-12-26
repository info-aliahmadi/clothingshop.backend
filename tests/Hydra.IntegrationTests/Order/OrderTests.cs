using System.Net;
using Hydra.Auth.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.IntegrationTests.Infrastructure;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using OrderRow = Hydra.Ecommerce.Core.Domain.Order;

namespace Hydra.IntegrationTests.Order;

public class OrderTests(PostgresFixture postgres) : ApiTest(postgres)
{
    [Fact]
    public async Task CreateOrder_EmptyOrZeroNetQuantity_LeavesNoOrder()
    {
        await WithServiceAsync<IOrderService>(async orders =>
        {
            var empty = await orders.CreateOrder(17, new());
            empty.Status.ShouldBe(ResultStatusEnum.Failed);

            var duplicate = await orders.CreateOrder(17, new()
            {
                Items = [new() { ProductVariantId = 1, Quantity = 2 }, new() { ProductVariantId = 1, Quantity = -2 }]
            });
            duplicate.Status.ShouldBe(ResultStatusEnum.InvalidValidation);
        });
        await WithDatabaseAsync(async db => (await db.Set<OrderRow>().AnyAsync()).ShouldBeFalse());
    }

    [Theory]
    [InlineData(OrderStatus.Cancelled, true, ResultStatusEnum.Succeeded)]
    [InlineData(OrderStatus.Complete, true, ResultStatusEnum.Failed)]
    [InlineData(OrderStatus.Pending, false, ResultStatusEnum.NotFound)]
    public async Task CancelOrder_RespectsOwnerAndOrderState(OrderStatus state, bool isOwner, ResultStatusEnum expected)
    {
        var order = new OrderRow
        {
            User = new User { UserName = "owner" }, OrderStatusId = state,
            AddressSnapshot = "{}", CustomerIp = "127.0.0.1", CreatedOnUtc = DateTime.UtcNow
        };
        await WithDatabaseAsync(async db =>
        {
            db.Add(order);
            await db.SaveChangesAsync();
        });
        await WithServiceAsync<IOrderService>(async orders =>
        {
            var requester = isOwner ? order.UserId : order.UserId + 1;
            var result = await orders.CancelOrder(requester, order.Id);
            result.Status.ShouldBe(expected, result.Message);
        });
        await WithDatabaseAsync(async db =>
            (await db.Set<OrderRow>().SingleAsync(o => o.Id == order.Id)).OrderStatusId.ShouldBe(state));
    }

    [Fact]
    public async Task CustomerEndpoints_AnonymousRequests_ReturnUnauthorized()
    {
        foreach (var route in new[] { "GetMyCartItems", "GetMyPaymentById?paymentId=1", "GetMyOrderById?orderId=1" })
        {
            using var response = await Client.GetAsync("/Order/" + route);
            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, route);
        }
    }
}
