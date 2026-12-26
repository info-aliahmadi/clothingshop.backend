using System.Security.Claims;
using Hydra.Kernel;
using Hydra.Kernel.GeneralModels;
using Hydra.Order.Core.Interfaces;
using Hydra.Order.Core.Models.Credit;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Order.Api.Handler
{
    public static class CreditHandler
    {
        public static async Task<IResult> GetBalance(ClaimsPrincipal userClaim, ICreditService creditService)
        {
            var userId = userClaim.GetUserId();
            var result = await creditService.GetBalanceAsync(userId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetTransactions(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            int pageIndex = 1,
            int pageSize = 10)
        {
            var userId = userClaim.GetUserId();
            var result = await creditService.GetTransactionsAsync(userId, pageIndex, pageSize);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetTopUps(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            int take = 50)
        {
            var userId = userClaim.GetUserId();
            var result = await creditService.GetTopUpsAsync(userId, take);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetTopUpById(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            int topUpId)
        {
            var userId = userClaim.GetUserId();
            var result = await creditService.GetTopUpByIdAsync(userId, topUpId);
            return Results.Ok(result);
        }

        public static async Task<IResult> CreateTopUp(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            IHttpContextAccessor httpContextAccessor,
            [FromBody] CreateCreditTopUpRequest request)
        {
            var userId = userClaim.GetUserId();
            request.CustomerIp = httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? string.Empty;
            var result = await creditService.CreateTopUpAsync(userId, request);
            return Results.Ok(result);
        }

        public static async Task<IResult> ConfirmTopUp(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            [FromBody] ConfirmCreditTopUpRequest request)
        {
            var userId = userClaim.GetUserId();
            var result = await creditService.ConfirmTopUpAsync(userId, request);
            return Results.Ok(result);
        }

        public static async Task<IResult> RedeemGiftCard(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            [FromBody] RedeemGiftCardToCreditRequest request)
        {
            var userId = userClaim.GetUserId();
            var result = await creditService.RedeemGiftCardAsync(userId, request);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminAccountList(
            ICreditService creditService,
            GridDataBound dataGrid)
        {
            var result = await creditService.GetAdminAccountListAsync(dataGrid);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminTopUpList(
            ICreditService creditService,
            GridDataBound dataGrid)
        {
            var result = await creditService.GetAdminTopUpListAsync(dataGrid);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminTopUpById(
            ICreditService creditService,
            int topUpId)
        {
            var result = await creditService.GetAdminTopUpByIdAsync(topUpId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminAccountByUserId(
            ICreditService creditService,
            int userId,
            int take = 50)
        {
            var result = await creditService.GetAdminAccountByUserIdAsync(userId, take);
            return Results.Ok(result);
        }

        public static async Task<IResult> CreateWithdrawal(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            [FromBody] CreateCreditWithdrawalRequest request)
        {
            var userId = userClaim.GetUserId();
            var result = await creditService.CreateWithdrawalAsync(userId, request);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyWithdrawals(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            int take = 50)
        {
            var userId = userClaim.GetUserId();
            var result = await creditService.GetMyWithdrawalsAsync(userId, take);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetMyWithdrawalById(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            int withdrawalId)
        {
            var userId = userClaim.GetUserId();
            var result = await creditService.GetMyWithdrawalByIdAsync(userId, withdrawalId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminWithdrawalList(
            ICreditService creditService,
            GridDataBound dataGrid)
        {
            var result = await creditService.GetAdminWithdrawalListAsync(dataGrid);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminWithdrawalById(
            ICreditService creditService,
            int withdrawalId)
        {
            var result = await creditService.GetAdminWithdrawalByIdAsync(withdrawalId);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetAdminUserPaymentAccounts(
            ICreditService creditService,
            int userId,
            int take = 50)
        {
            var result = await creditService.GetAdminUserPaymentAccountsAsync(userId, take);
            return Results.Ok(result);
        }

        public static async Task<IResult> RejectWithdrawal(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            [FromBody] RejectCreditWithdrawalRequest request)
        {
            var adminUserId = userClaim.GetUserId();
            var result = await creditService.RejectWithdrawalAsync(adminUserId, request);
            return Results.Ok(result);
        }

        public static async Task<IResult> MarkWithdrawalPaid(
            ClaimsPrincipal userClaim,
            ICreditService creditService,
            [FromBody] MarkCreditWithdrawalPaidRequest request)
        {
            var adminUserId = userClaim.GetUserId();
            var result = await creditService.MarkWithdrawalPaidAsync(adminUserId, request);
            return Results.Ok(result);
        }
    }
}
