using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Hydra.Kernel.GeneralModels;
using Hydra.Common.Core.Interfaces;
using Hydra.Common.Core.Models;
using Hydra.Kernel.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Hydra.Kernel;
using MiniValidation;

namespace Hydra.Common.Api.Handler
{
    public static class DiscountHandler
    {
        /// <summary>
        ///
        /// </summary>
        /// <param name="discountService"></param>
        /// <param name="discountId"></param>
        /// <returns></returns>
        public static async Task<IResult> GetDiscount(ClaimsPrincipal userClaim, IDiscountService discountService, GetDiscountRequest discountRequest)
        {
            if (!MiniValidator.TryValidate(discountRequest, out _)
                || HydraHelper.ExceedsMaxLength(discountRequest.CouponCode, InputLengthLimits.CouponCode))
            {
                var invalid = new Result<DiscountModel>
                {
                    Status = ResultStatusEnum.InvalidValidation,
                    Message = "Coupon code exceeds the maximum allowed length.",
                };
                return Results.Ok(invalid);
            }

            var userId = userClaim.GetUserId();
            var result = await discountService.GetDiscountByCouponCode(userId, discountRequest.CouponCode);
            return Results.Ok(result);
        }

        public class GetDiscountRequest
        {
            [Required]
            [MaxLength(InputLengthLimits.CouponCode)]
            public string CouponCode { get; set; }
        }
        /// <summary>
        ///
        /// </summary>
        /// <param name="discountService"></param>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public static async Task<IResult> GetList(IDiscountService discountService, GridDataBound dataGrid)
        {
            var result = await discountService.GetList(dataGrid);
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="discountService"></param>
        /// <returns></returns>
        public static async Task<IResult> GetListForSelect(IDiscountService discountService)
        {
            var result = await discountService.GetListForSelect();
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="discountService"></param>
        /// <param name="discountId"></param>
        /// <returns></returns>
        public static async Task<IResult> GetDiscountById(IDiscountService discountService, int discountId)
        {
            var result = await discountService.GetById(discountId);
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="userClaim"></param>
        /// <param name="discountService"></param>
        /// <param name="discountModel"></param>
        /// <returns></returns>
        public static async Task<IResult> AddDiscount(IDiscountService discountService, [FromBody] DiscountModel discountModel)
        {
            var result = await discountService.Add(discountModel);
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="userClaim"></param>
        /// <param name="discountService"></param>
        /// <param name="discountModel"></param>
        /// <returns></returns>
        public static async Task<IResult> UpdateDiscount(ClaimsPrincipal userClaim, IDiscountService discountService, [FromBody] DiscountModel discountModel)
        {
            var result = await discountService.Update(discountModel);
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="discountService"></param>
        /// <param name="discountId"></param>
        /// <returns></returns>
        public static async Task<IResult> DeleteDiscount(IDiscountService discountService, int discountId)
        {
            var result = await discountService.Delete(discountId);
            return Results.Ok(result);
        }

    }
}