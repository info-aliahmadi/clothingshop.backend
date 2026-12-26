using System.Security.Claims;
using Hydra.Kernel;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Models.GiftCard;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Order.Api.Handler
{
    public static class GiftCardHandler
    {
        public static async Task<IResult> Purchase(
            ClaimsPrincipal userClaim,
            IGiftCardService giftCardService,
            IHttpContextAccessor httpContextAccessor,
            [FromBody] PurchaseGiftCardRequest request)
        {
            var userId = userClaim.GetUserId();
            request.CustomerIp = httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? string.Empty;
            var result = await giftCardService.PurchaseAsync(userId, request);
            return Results.Ok(result);
        }

        public static async Task<IResult> ConfirmPurchase(
            ClaimsPrincipal userClaim,
            IGiftCardService giftCardService,
            [FromBody] ConfirmGiftCardPurchaseRequest request)
        {
            var userId = userClaim.GetUserId();
            var result = await giftCardService.ConfirmPurchaseAsync(userId, request);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyPurchasedById(
            ClaimsPrincipal userClaim,
            IGiftCardService giftCardService,
            int giftCardId)
        {
            var userId = userClaim.GetUserId();
            var result = await giftCardService.GetMyPurchasedByIdAsync(userId, giftCardId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyList(
            ClaimsPrincipal userClaim,
            IGiftCardService giftCardService,
            int take = 50)
        {
            var userId = userClaim.GetUserId();
            var result = await giftCardService.GetMyListAsync(userId, take);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyPurchases(
            ClaimsPrincipal userClaim,
            IGiftCardService giftCardService,
            int pageIndex = 1,
            int pageSize = 10)
        {
            var userId = userClaim.GetUserId();
            var result = await giftCardService.GetMyPurchasesAsync(userId, pageIndex, pageSize);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyPurchaseById(
            ClaimsPrincipal userClaim,
            IGiftCardService giftCardService,
            int purchaseId)
        {
            var userId = userClaim.GetUserId();
            var result = await giftCardService.GetMyPurchaseByIdAsync(userId, purchaseId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyActiveCount(
            ClaimsPrincipal userClaim,
            IGiftCardService giftCardService)
        {
            var userId = userClaim.GetUserId();
            var result = await giftCardService.GetMyActiveCountAsync(userId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminList(
            IGiftCardService giftCardService,
            GridDataBound dataGrid)
        {
            var result = await giftCardService.GetAdminListAsync(dataGrid);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminById(
            IGiftCardService giftCardService,
            int giftCardId)
        {
            var result = await giftCardService.GetAdminByIdAsync(giftCardId);
            return Results.Ok(result);
        }

        public static async Task<IResult> DisableByAdmin(
            IGiftCardService giftCardService,
            int giftCardId)
        {
            var result = await giftCardService.DisableByAdminAsync(giftCardId);
            return Results.Ok(result);
        }

        public static async Task<IResult> EnableByAdmin(
            IGiftCardService giftCardService,
            int giftCardId)
        {
            var result = await giftCardService.EnableByAdminAsync(giftCardId);
            return Results.Ok(result);
        }
    }
}
