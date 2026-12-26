using Hydra.Common.Api.Services;
using Hydra.Common.Core.Models;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Kernel.Resources;
using Microsoft.Extensions.Localization;
using NSubstitute;

namespace Hydra.UnitTests.Common;

public class DiscountTests
{
    private readonly DiscountModel discount = new()
    {
        Name = "Winter sale", UsePercentage = true, DiscountPercentage = 10,
        DiscountTypeId = DiscountType.AssignedToCouponCode, RequiresCouponCode = true, CouponCode = "SALE"
    };

    private async Task AssertRejected(string property)
    {
        var writes = Substitute.For<ICommandRepository>();
        var service = new DiscountService(Substitute.For<IQueryRepository>(), writes,
            Substitute.For<IStringLocalizer<SharedResource>>());

        var result = await service.Add(discount);

        result.Status.ShouldBe(ResultStatusEnum.InvalidValidation);
        result.Errors.Single().Property.ShouldBe(property);
        writes.ReceivedCalls().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public Task Add_PercentageOutsideRange_IsRejected(int percentage)
    {
        discount.DiscountPercentage = percentage;
        return AssertRejected(nameof(discount.DiscountPercentage));
    }

    [Fact]
    public Task Add_EndBeforeStart_IsRejected()
    {
        discount.StartDateUtc = DateTime.UnixEpoch;
        discount.EndDateUtc = DateTime.UnixEpoch.AddDays(-1);
        return AssertRejected(nameof(discount.EndDateUtc));
    }

    [Fact]
    public Task Add_BlankCoupon_IsRejected()
    {
        discount.CouponCode = " ";
        return AssertRejected(nameof(discount.CouponCode));
    }

    [Fact]
    public Task Add_NegativeFixedAmount_IsRejected()
    {
        discount.UsePercentage = false;
        discount.DiscountAmount = -1;
        return AssertRejected(nameof(discount.DiscountAmount));
    }

    [Fact]
    public Task Add_PerCustomerLimitOfZero_IsRejected()
    {
        discount.DiscountLimitationId = DiscountLimitationType.NTimesPerCustomer;
        discount.LimitationTimes = 0;
        return AssertRejected(nameof(discount.LimitationTimes));
    }
}
