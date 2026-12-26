using System.Security.Claims;
using Hydra.Kernel;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Models.Return;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Order.Api.Handler
{
    public static class OrderReturnHandler
    {
        public static async Task<IResult> Create(
            ClaimsPrincipal userClaim,
            IOrderReturnService returnService,
            [FromBody] CreateOrderReturnRequest request)
        {
            var userId = userClaim.GetUserId();
            var result = await returnService.CreateAsync(userId, request);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyList(
            ClaimsPrincipal userClaim,
            IOrderReturnService returnService,
            int take = 50)
        {
            var userId = userClaim.GetUserId();
            var result = await returnService.GetMyListAsync(userId, take);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyById(
            ClaimsPrincipal userClaim,
            IOrderReturnService returnService,
            int returnId)
        {
            var userId = userClaim.GetUserId();
            var result = await returnService.GetMyByIdAsync(userId, returnId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminList(
            IOrderReturnService returnService,
            GridDataBound dataGrid)
        {
            var result = await returnService.GetAdminListAsync(dataGrid);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminById(
            IOrderReturnService returnService,
            int returnId)
        {
            var result = await returnService.GetAdminByIdAsync(returnId);
            return Results.Ok(result);
        }

        public static async Task<IResult> Approve(
            ClaimsPrincipal userClaim,
            IOrderReturnService returnService,
            [FromBody] ApproveOrderReturnRequest request)
        {
            var adminUserId = userClaim.GetUserId();
            var result = await returnService.ApproveAsync(adminUserId, request);
            return Results.Ok(result);
        }

        public static async Task<IResult> Reject(
            ClaimsPrincipal userClaim,
            IOrderReturnService returnService,
            [FromBody] RejectOrderReturnRequest request)
        {
            var adminUserId = userClaim.GetUserId();
            var result = await returnService.RejectAsync(adminUserId, request);
            return Results.Ok(result);
        }
    }
}
