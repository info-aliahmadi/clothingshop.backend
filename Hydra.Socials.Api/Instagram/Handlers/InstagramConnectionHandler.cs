using System.Security.Claims;
using Hydra.Kernel;
using Hydra.Socials.Core.Instagram.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Hydra.Socials.Api.Instagram.Handlers
{
    public static class InstagramConnectionHandler
    {
        public static async Task<IResult> GetConnection(IInstagramConnectionService service)
        {
            var result = await service.GetConnectionAsync();
            return Results.Ok(result);
        }

        public static IResult GetConfigurationStatus(IInstagramConnectionService service)
        {
            var result = service.GetConfigurationStatus();
            return Results.Ok(result);
        }

        public static async Task<IResult> StartOAuth(ClaimsPrincipal user, IInstagramConnectionService service)
        {
            var userId = user.GetUserId();
            var result = await service.GetAuthorizationUrlAsync(userId);
            return Results.Ok(result);
        }

        public static async Task<IResult> OAuthCallback(
            IInstagramConnectionService service,
            string? code,
            string? state,
            string? error)
        {
            if (!string.IsNullOrWhiteSpace(error))
            {
                return Results.Redirect(service.BuildFrontendRedirect($"error={Uri.EscapeDataString(error)}"));
            }

            var result = await service.HandleOAuthCallbackAsync(code ?? string.Empty, state ?? string.Empty);
            return Results.Redirect(result.Data ?? service.BuildFrontendRedirect("error=unknown"));
        }

        public static async Task<IResult> Disconnect(ClaimsPrincipal user, IInstagramConnectionService service)
        {
            var userId = user.GetUserId();
            var result = await service.DisconnectAsync(userId);
            return Results.Ok(result);
        }
    }
}
