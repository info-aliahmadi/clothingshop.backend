using System.Security.Claims;
using Hydra.Kernel;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Order.Api.Handler
{
    public static class OrderHandler
    {


        // --- User-facing endpoints ---

        public static async Task<IResult> GetMyOrders(
            ClaimsPrincipal userClaim,
            IOrderService orderService,
            int pageIndex = 1,
            int pageSize = 10)
        {
            var userId = userClaim.GetUserId();
            var result = await orderService.GetMyOrders(userId, pageIndex, pageSize);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyOrderById(ClaimsPrincipal userClaim, IOrderService orderService, int orderId)
        {
            var userId = userClaim.GetUserId();
            var result = await orderService.GetMyOrderById(userId, orderId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyOrderItems(ClaimsPrincipal userClaim, IOrderService orderService, int orderId)
        {
            var userId = userClaim.GetUserId();
            var result = await orderService.GetMyOrderItems(userId, orderId);
            return Results.Ok(result);
        }
        public static async Task<IResult> GetMyStatistics(ClaimsPrincipal userClaim, IOrderService orderService)
        {
            var userId = userClaim.GetUserId();
            var result = await orderService.GetMyStatistics(userId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminDashboardOverview(IOrderService orderService)
        {
            var result = await orderService.GetAdminDashboardOverview();
            return Results.Ok(result);
        }

        public static async Task<IResult> CreateOrder(ClaimsPrincipal userClaim, IOrderService orderService, IHttpContextAccessor httpContextAccessor, [FromBody] CreateOrderRequest request)
        {
            var userId = userClaim.GetUserId();
            request.CustomerIp = httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? string.Empty;
            Console.WriteLine("[request.CustomerIp] :" + request.CustomerIp);
            var result = await orderService.CreateOrder(userId, request);
            return Results.Ok(result);
        }

        public static async Task<IResult> CancelMyOrder(ClaimsPrincipal userClaim, IOrderService orderService, CancelOrderRequest order)
        {
            var userId = userClaim.GetUserId();
            var result = await orderService.CancelOrder(userId, order.OrderId);
            return Results.Ok(result);
        }

        public static async Task<IResult> DownloadInvoice(ClaimsPrincipal userClaim, IOrderService orderService, int orderId)
        {
            var userId = userClaim.GetUserId();
            var result = await orderService.DownloadInvoice(userId, orderId);
            if (result.Status != ResultStatusEnum.Succeeded || result.Data == null)
            {
                return Results.Json(result, statusCode: result.Status == ResultStatusEnum.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest);
            }

            return Results.File(result.Data, "application/pdf", $"invoice-{orderId}.pdf");
        }

        public static async Task<IResult> DownloadAdminInvoice(IOrderService orderService, int orderId)
        {
            var result = await orderService.DownloadAdminInvoice(orderId);
            if (result.Status != ResultStatusEnum.Succeeded || result.Data == null)
            {
                return Results.Json(result, statusCode: result.Status == ResultStatusEnum.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest);
            }

            return Results.File(result.Data, "application/pdf", $"invoice-{orderId}.pdf");
        }

        public static async Task<IResult> ConfirmOrder(ClaimsPrincipal userClaim, IOrderService orderService, ConfirmOrderRequest confirmOrderRequest)
        {
            var userId = userClaim.GetUserId();
            if (string.IsNullOrEmpty(confirmOrderRequest.Authority))
            {
                return Results.BadRequest();
            }
            var result = await orderService.ConfirmOrder(userId, confirmOrderRequest);
            return Results.Ok(result);
        }

        public static async Task<IResult> RetryPayment(ClaimsPrincipal userClaim, IOrderService orderService, RetryOrderRequest order)
        {
            var userId = userClaim.GetUserId();
            var result = await orderService.RetryPayment(userId, order.OrderId);
            return Results.Ok(result);
        }
        /// <summary>
        ///
        /// </summary>
        /// <param name="orderService"></param>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public static async Task<IResult> GetList(IOrderService orderService, GridDataBound dataGrid)
        {
            var result = await orderService.GetList(dataGrid);
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="orderService"></param>
        /// <param name="orderId"></param>
        /// <returns></returns>
        public static async Task<IResult> GetOrderById(IOrderService orderService, int orderId)
        {
            var result = await orderService.GetById(orderId);
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="userClaim"></param>
        /// <param name="orderService"></param>
        /// <param name="orderModel"></param>
        /// <returns></returns>
        public static async Task<IResult> UpdateOrder(ClaimsPrincipal userClaim, IOrderService orderService, [FromBody] OrderModel orderModel)
        {
            var result = await orderService.Update(orderModel);
            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userClaim"></param>
        /// <param name="orderService"></param>
        /// <param name="orderModel"></param>
        /// <returns></returns>
        public static async Task<IResult> UpdateOrderState(ClaimsPrincipal userClaim, IOrderService orderService, [FromBody] OrderChangeStatusModel orderStatusModel)
        {
            var result = await orderService.UpdateState(orderStatusModel);
            return Results.Ok(result);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="orderService"></param>
        /// <param name="orderId"></param>
        /// <returns></returns>
        public static async Task<IResult> DeleteOrder(IOrderService orderService, int orderId)
        {
            var result = await orderService.Delete(orderId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetTrashList(IOrderService orderService, GridDataBound dataGrid)
        {
            var result = await orderService.GetTrashList(dataGrid);
            return Results.Ok(result);
        }

        public static async Task<IResult> RestoreOrder(IOrderService orderService, int orderId)
        {
            var result = await orderService.Restore(orderId);
            return Results.Ok(result);
        }

        public static async Task<IResult> RemoveOrder(IOrderService orderService, int orderId)
        {
            var result = await orderService.Remove(orderId);
            return Results.Ok(result);
        }

        public static async Task<IResult> CancelOrderByAdmin(IOrderService orderService, int orderId)
        {
            var result = await orderService.CancelOrderByAdmin(orderId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetOrderNotes(IOrderService orderService, int orderId)
        {
            var result = await orderService.GetOrderNotes(orderId);
            return Results.Ok(result);
        }

        public static async Task<IResult> AddOrderNote(ClaimsPrincipal userClaim, IOrderService orderService, [FromBody] OrderNoteModel noteModel)
        {
            var userId = userClaim.GetUserId();
            var result = await orderService.AddOrderNote(userId, noteModel);
            return Results.Ok(result);
        }

    }
}