using Hydra.Ai.Api.Handler;
using Hydra.Ai.Api.Services;
using Hydra.Ai.Core.Interfaces;
using Hydra.Ai.Core.Models;
using Hydra.Cms.Core.Constants;
using Hydra.Ecommerce.Core.Constants;
using Hydra.Infrastructure.ModuleExtension;
using Hydra.Infrastructure.Security.Extension;
using Hydra.Infrastructure.Security.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.Ai.Api.Endpoints
{
    public class AiModule : IModule
    {
        private const string API_SCHEMA = "/Ai";

        public IServiceCollection RegisterModules(IServiceCollection services, IConfiguration configuration)
        {
            services.AddMemoryCache();
            services.AddSingleton(new CatalogContext(configuration));
            services.AddHttpClient<IAiSettingService, AiSettingService>();
            services.AddHttpClient<ILlmClient, LlmClient>();
            services.AddHttpClient<IImageGenerationClient, ImageGenerationClient>();
            services.AddHttpClient<IProductImporterService, ProductImporterService>()
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
                {
                    AutomaticDecompression = System.Net.DecompressionMethods.All
                });
            services.AddScoped<IAiProductImageService, AiProductImageService>();
            services.AddScoped<IAiGiftFinderService, AiGiftFinderService>();

            return services;
        }

        public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            // Public customer-facing gift finder with rate limiting & health check
            endpoints.MapPost(API_SCHEMA + "/FindGifts", AiHandler.FindGifts)
                .AllowAnonymous()
                .RequireRateLimiting(RateLimiterPolicies.AiGiftFinderPolicy);

            endpoints.MapGet(API_SCHEMA + "/Status", AiHandler.GetStatus).AllowAnonymous();

            // Admin: AI / LLM service configuration management
            endpoints.MapGet(API_SCHEMA + "/GetSettings", AiHandler.GetSettings)
                .RequirePermission(EcommercePermissionTypes.SALE_PRODUCT_MANAGEMENT);

            endpoints.MapPost(API_SCHEMA + "/AddOrUpdateSettings", AiHandler.AddOrUpdateSettings)
                .RequirePermission(EcommercePermissionTypes.SALE_PRODUCT_MANAGEMENT);

            endpoints.MapPost(API_SCHEMA + "/TestConnection", AiHandler.TestConnection)
                .RequirePermission(EcommercePermissionTypes.SALE_PRODUCT_MANAGEMENT);

            // Admin: One-click product importer & extractor from URL
            endpoints.MapPost(API_SCHEMA + "/ExtractProductFromUrl", AiHandler.ExtractProductFromUrl)
                .RequirePermission(EcommercePermissionTypes.SALE_PRODUCT_MANAGEMENT);

            // Admin: AI SEO generator for product title, description, and keywords
            endpoints.MapPost(API_SCHEMA + "/GenerateProductSeo", AiHandler.GenerateProductSeo)
                .RequirePermission(EcommercePermissionTypes.SALE_PRODUCT_MANAGEMENT);

            // Admin: AI description formatter & enhancer (matching URL extractor format)
            endpoints.MapPost(API_SCHEMA + "/FormatProductDescription", AiHandler.FormatProductDescription)
                .RequirePermission(EcommercePermissionTypes.SALE_PRODUCT_MANAGEMENT);

            // Admin: AI article content formatter & enhancer
            endpoints.MapPost(API_SCHEMA + "/FormatArticleContent", AiHandler.FormatArticleContent)
                .RequirePermission(CmsPermissionTypes.CMS_ARTICLE_MANAGEMENT);

            // Admin: AI article SEO generator for metaTitle, metaDescription, and metaKeywords
            endpoints.MapPost(API_SCHEMA + "/GenerateArticleSeo", AiHandler.GenerateArticleSeo)
                .RequirePermission(CmsPermissionTypes.CMS_ARTICLE_MANAGEMENT);

            // Admin: AI product image generator (1-3 reference images -> FileStorage uploads)
            endpoints.MapPost(API_SCHEMA + "/GenerateProductImages", AiHandler.GenerateProductImages)
                .RequirePermission(EcommercePermissionTypes.SALE_PRODUCT_MANAGEMENT);

            return endpoints;
        }
    }
}
