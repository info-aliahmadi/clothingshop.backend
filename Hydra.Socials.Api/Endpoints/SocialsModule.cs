using Hydra.Infrastructure.ModuleExtension;
using Hydra.Infrastructure.Security.Extension;
using Hydra.Socials.Api.Instagram.Handlers;
using Hydra.Socials.Api.Instagram.Services;
using Hydra.Socials.Core.Constants;
using Hydra.Socials.Core.Instagram.Configuration;
using Hydra.Socials.Core.Instagram.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.Socials.Api.Endpoints
{
    public class SocialsModule : IModule
    {
        private const string API_SCHEMA = "/Socials";

        public IServiceCollection RegisterModules(IServiceCollection services, IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            services.Configure<InstagramOptions>(configuration.GetSection(InstagramOptions.SectionName));
            services.AddSingleton<InstagramTokenProtector>();
            services.AddSingleton<InstagramOAuthStateService>();
            services.AddHttpClient<IInstagramGraphClient, InstagramGraphClient>();
            services.AddScoped<IInstagramConnectionService, InstagramConnectionService>();
            services.AddScoped<IInstagramMessagingService, InstagramMessagingService>();
            services.AddScoped<IInstagramPublishService, InstagramPublishService>();
            services.AddScoped<IInstagramCommentService, InstagramCommentService>();
            services.AddScoped<IInstagramInsightsService, InstagramInsightsService>();
            services.AddScoped<IInstagramShareProductService, InstagramShareProductService>();
            services.AddScoped<InstagramPublishJobs>();
            services.AddScoped<InstagramCommentJobs>();
            services.AddHostedService<InstagramPublishRecurringRegistration>();
            return services;
        }

        public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            var ig = API_SCHEMA + "/Instagram";

            // Phase 1 — connection
            endpoints.MapGet(ig + "/GetConnection", InstagramConnectionHandler.GetConnection)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_CONNECTION);
            endpoints.MapGet(ig + "/GetConfigurationStatus", InstagramConnectionHandler.GetConfigurationStatus)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_CONNECTION);
            endpoints.MapGet(ig + "/OAuth/Start", InstagramConnectionHandler.StartOAuth)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_CONNECTION);
            endpoints.MapGet(ig + "/OAuth/Callback", InstagramConnectionHandler.OAuthCallback)
                .AllowAnonymous();
            endpoints.MapPost(ig + "/Disconnect", InstagramConnectionHandler.Disconnect)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_CONNECTION);

            // Phase 2 — inbox / DMs
            endpoints.MapGet(ig + "/GetConversations", InstagramInboxHandler.GetConversations)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_INBOX);
            endpoints.MapGet(ig + "/GetConversationDetail", InstagramInboxHandler.GetConversationDetail)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_INBOX);
            endpoints.MapGet(ig + "/ReadConversation", InstagramInboxHandler.ReadConversation)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_INBOX);
            endpoints.MapGet(ig + "/GetUnreadCount", InstagramInboxHandler.GetUnreadCount)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_INBOX);
            endpoints.MapPost(ig + "/Reply", InstagramInboxHandler.Reply)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_INBOX);

            // Phase 3 — publish / schedule
            endpoints.MapPost(ig + "/CreatePublishJob", InstagramPublishHandler.Create)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_PUBLISH);
            endpoints.MapGet(ig + "/GetPublishJobs", InstagramPublishHandler.GetJobs)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_PUBLISH);
            endpoints.MapGet(ig + "/GetPublishJobById", InstagramPublishHandler.GetJobById)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_PUBLISH);
            endpoints.MapPost(ig + "/CancelPublishJob", InstagramPublishHandler.Cancel)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_PUBLISH);
            endpoints.MapPost(ig + "/ReschedulePublishJob", InstagramPublishHandler.Reschedule)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_PUBLISH);
            endpoints.MapGet(ig + "/GetRemoteMedia", InstagramPublishHandler.GetRemoteMedia)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_PUBLISH);
            endpoints.MapGet(ig + "/GetPublicFeed", InstagramPublishHandler.GetPublicFeed)
                .AllowAnonymous();

            // Phase 4 — comments + keyword rules
            endpoints.MapGet(ig + "/GetComments", InstagramCommentHandler.GetComments)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS);
            endpoints.MapPost(ig + "/SyncComments", InstagramCommentHandler.SyncComments)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS);
            endpoints.MapPost(ig + "/ReplyToComment", InstagramCommentHandler.Reply)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS);
            endpoints.MapPost(ig + "/PrivateReplyToComment", InstagramCommentHandler.PrivateReply)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS);
            endpoints.MapPost(ig + "/HideComment", InstagramCommentHandler.Hide)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS);
            endpoints.MapPost(ig + "/DeleteComment", InstagramCommentHandler.Delete)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS);
            endpoints.MapGet(ig + "/GetCommentRules", InstagramCommentHandler.GetRules)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS);
            endpoints.MapPost(ig + "/UpsertCommentRule", InstagramCommentHandler.UpsertRule)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS);
            endpoints.MapPost(ig + "/DeleteCommentRule", InstagramCommentHandler.DeleteRule)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS);

            // Phase 5 — insights + product share
            endpoints.MapGet(ig + "/GetInsightsDashboard", InstagramInsightsHandler.GetDashboard)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_INSIGHTS);
            endpoints.MapGet(ig + "/GetProductShareDraft", InstagramShareProductHandler.GetDraft)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_PUBLISH);
            endpoints.MapPost(ig + "/ShareProduct", InstagramShareProductHandler.Share)
                .RequirePermission(SocialPermissionTypes.SOCIALS_INSTAGRAM_PUBLISH);

            // Webhooks (Meta)
            endpoints.MapGet(ig + "/Webhook", InstagramWebhookHandler.Verify).AllowAnonymous();
            endpoints.MapPost(ig + "/Webhook", InstagramWebhookHandler.Receive).AllowAnonymous();

            return endpoints;
        }
    }
}
