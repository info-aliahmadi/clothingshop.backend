using System.Security.Claims;
using Hydra.Kernel;
using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Socials.Api.Instagram.Handlers
{
    public static class InstagramPublishHandler
    {
        public static async Task<IResult> Create(
            ClaimsPrincipal user,
            IInstagramPublishService service,
            [FromBody] InstagramCreatePublishModel model)
        {
            var result = await service.CreateAsync(user.GetUserId(), model);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetJobs(IInstagramPublishService service, string? status)
        {
            var result = await service.GetJobsAsync(status);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetJobById(IInstagramPublishService service, int jobId)
        {
            var result = await service.GetJobByIdAsync(jobId);
            return Results.Ok(result);
        }

        public static async Task<IResult> Cancel(IInstagramPublishService service, int jobId)
        {
            var result = await service.CancelAsync(jobId);
            return Results.Ok(result);
        }

        public static async Task<IResult> Reschedule(
            IInstagramPublishService service,
            [FromBody] InstagramRescheduleModel model)
        {
            var result = await service.RescheduleAsync(model);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetRemoteMedia(IInstagramPublishService service, int? limit)
        {
            var result = await service.GetRemoteMediaAsync(limit ?? 25);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetPublicFeed(IInstagramPublishService service, int? limit)
        {
            var result = await service.GetPublicFeedAsync(limit ?? 4);
            return Results.Ok(result);
        }
    }
}
