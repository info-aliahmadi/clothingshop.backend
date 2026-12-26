using Hydra.Socials.Core.Instagram.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Hydra.Socials.Api.Instagram.Handlers
{
    public static class InstagramWebhookHandler
    {
        public static IResult Verify(
            IInstagramMessagingService service,
            [FromQuery(Name = "hub.mode")] string? hubMode,
            [FromQuery(Name = "hub.verify_token")] string? hubVerifyToken,
            [FromQuery(Name = "hub.challenge")] string? hubChallenge)
        {
            var challenge = service.VerifyWebhookChallenge(
                hubMode ?? string.Empty,
                hubVerifyToken ?? string.Empty,
                hubChallenge ?? string.Empty);

            if (challenge == null)
            {
                return Results.Unauthorized();
            }

            return Results.Text(challenge, "text/plain");
        }

        public static async Task<IResult> Receive(
            HttpRequest request,
            IInstagramMessagingService messagingService,
            IInstagramCommentService commentService,
            ILoggerFactory loggerFactory)
        {
            var logger = loggerFactory.CreateLogger("InstagramWebhook");
            request.EnableBuffering();
            using var reader = new StreamReader(request.Body, leaveOpen: true);
            var rawBody = await reader.ReadToEndAsync();
            request.Body.Position = 0;

            var signature = request.Headers["X-Hub-Signature-256"].FirstOrDefault();
            if (!messagingService.VerifyWebhookSignature(rawBody, signature))
            {
                logger.LogWarning("Instagram webhook signature validation failed");
                return Results.Unauthorized();
            }

            try
            {
                await messagingService.ProcessWebhookPayloadAsync(rawBody);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Instagram messaging webhook processing failed");
            }

            try
            {
                await commentService.ProcessWebhookPayloadAsync(rawBody);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Instagram comments webhook processing failed");
            }

            return Results.Ok();
        }
    }
}
