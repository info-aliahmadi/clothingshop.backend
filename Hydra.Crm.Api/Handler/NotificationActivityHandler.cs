using System.Security.Claims;
using Hydra.Infrastructure.Notification.Interface;
using Hydra.Kernel;
using Hydra.Kernel.GeneralModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Crm.Api.Handler
{
    public static class NotificationActivityHandler
    {
        public static IResult GetMyNotificationActivities(
            ClaimsPrincipal userClaim,
            INotificationActivityService activityService,
            [FromQuery] int take = 20)
        {
            var userId = userClaim.GetUserId();
            var result = activityService.GetMyActivities(userId, take);
            return Results.Ok(result);
        }

        public static IResult GetAdminNotificationActivities(
            INotificationActivityService activityService,
            [FromQuery] int take = 20)
        {
            var result = activityService.GetAdminActivities(take);
            return Results.Ok(result);
        }

        public static IResult GetRecentNotificationActivities(
            INotificationActivityService activityService,
            [FromQuery] int take = 20)
        {
            var result = activityService.GetRecentActivities(take);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetNotificationActivities(
            INotificationActivityService activityService,
            [FromBody] GridDataBound dataGrid)
        {
            var result = await activityService.GetFilteredActivitiesAsync(dataGrid);
            return Results.Ok(result);
        }
    }
}
