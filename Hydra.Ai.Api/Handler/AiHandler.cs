using System.Security.Claims;
using Hydra.Ai.Core.Interfaces;
using Hydra.Ai.Core.Models;
using Hydra.Kernel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Hydra.Ai.Api.Handler
{
    public static class AiHandler
    {
        public static async Task<IResult> ExtractProductFromUrl(
            ClaimsPrincipal userClaim,
            IProductImporterService importerService,
            [FromBody] ProductImportRequest request,
            CancellationToken cancellationToken)
        {
            var userId = userClaim.GetUserId();
            var result = await importerService.ExtractFromUrlAsync(userId, request, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> GenerateProductSeo(
            IProductImporterService importerService,
            [FromBody] ProductSeoRequest request,
            CancellationToken cancellationToken)
        {
            var result = await importerService.GenerateProductSeoAsync(request, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> GenerateArticleSeo(
            IProductImporterService importerService,
            [FromBody] ArticleSeoRequest request,
            CancellationToken cancellationToken)
        {
            var result = await importerService.GenerateArticleSeoAsync(request, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> FormatProductDescription(
            IProductImporterService importerService,
            [FromBody] FormatProductDescriptionRequest request,
            CancellationToken cancellationToken)
        {
            var result = await importerService.FormatProductDescriptionAsync(request, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> FormatArticleContent(
            IProductImporterService importerService,
            [FromBody] FormatArticleContentRequest request,
            CancellationToken cancellationToken)
        {
            var result = await importerService.FormatArticleContentAsync(request, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> GenerateProductImages(
            ClaimsPrincipal userClaim,
            IAiProductImageService productImageService,
            [FromBody] GenerateProductImagesRequest request,
            CancellationToken cancellationToken)
        {
            var userId = userClaim.GetUserId();
            var result = await productImageService.GenerateProductImagesAsync(userId, request, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> FindGifts(
            IAiGiftFinderService giftFinderService,
            [FromBody] GiftFinderRequest request,
            CancellationToken cancellationToken)
        {
            var result = await giftFinderService.FindGiftsAsync(request, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> GetSettings(
            IAiSettingService settingService,
            CancellationToken cancellationToken)
        {
            var result = await settingService.GetSettingsForDashboardAsync(cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> AddOrUpdateSettings(
            IAiSettingService settingService,
            [FromBody] AiSettingsModel model,
            CancellationToken cancellationToken)
        {
            var result = await settingService.AddOrUpdateSettingsAsync(model, cancellationToken);
            return Results.Ok(result);
        }

        public static async Task<IResult> TestConnection(
            IAiSettingService settingService,
            [FromBody] TestAiConnectionRequest? request,
            CancellationToken cancellationToken)
        {
            var result = await settingService.TestConnectionAsync(request, cancellationToken);
            return Results.Ok(result);
        }

        public static IResult GetStatus(IAiSettingService settingService)
        {
            var s = settingService.GetCurrentSettings();
            var safeInfo = new
            {
                isEnabled = s.IsEnabled,
                provider = s.Provider,
                model = s.Model,
                hasApiKey = !string.IsNullOrWhiteSpace(s.ApiKey),
                timeoutSeconds = s.TimeoutSeconds,
                imageProvider = s.ImageProvider,
                imageModel = s.ImageModel,
                hasImageApiKey = !string.IsNullOrWhiteSpace(s.ImageApiKey) || !string.IsNullOrWhiteSpace(s.ApiKey),
                imageTimeoutSeconds = s.ImageTimeoutSeconds
            };

            return Results.Ok(safeInfo);
        }
    }
}
