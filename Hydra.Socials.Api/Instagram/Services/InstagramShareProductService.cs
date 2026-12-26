using System.Net;
using System.Text.RegularExpressions;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Socials.Core.Instagram.Domain;
using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramShareProductService : IInstagramShareProductService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly IInstagramPublishService _publishService;
        private readonly IConfiguration _configuration;

        public InstagramShareProductService(
            IQueryRepository queryRepository,
            IInstagramPublishService publishService,
            IConfiguration configuration)
        {
            _queryRepository = queryRepository;
            _publishService = publishService;
            _configuration = configuration;
        }

        /// <summary>Instagram carousel allows at most 10 items.</summary>
        private const int MaxShareImages = 10;

        public async Task<Result<InstagramProductShareDraftModel>> GetDraftAsync(int productId)
        {
            var result = new Result<InstagramProductShareDraftModel>();
            var product = await LoadProductAsync(productId);
            if (product == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Product not found.";
                return result;
            }

            var fileIds = CollectImageFileIds(product);
            if (fileIds.Count == 0)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Product has no images to share.";
                return result;
            }

            result.Data = BuildDraft(product, fileIds);
            return result;
        }

        public async Task<Result<InstagramMediaJobModel>> ShareAsync(int adminUserId, InstagramShareProductModel model)
        {
            var result = new Result<InstagramMediaJobModel>();
            if (model.ProductId <= 0)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "ProductId is required.";
                return result;
            }

            var product = await LoadProductAsync(model.ProductId);
            if (product == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Product not found.";
                return result;
            }

            var fileIds = CollectImageFileIds(product);
            if (fileIds.Count == 0)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Product has no images to share.";
                return result;
            }

            var draft = BuildDraft(product, fileIds);
            var caption = string.IsNullOrWhiteSpace(model.Caption)
                ? draft.Caption
                : Truncate(model.Caption.Trim(), 2200);

            var mediaType = fileIds.Count >= 2
                ? InstagramPublishMediaType.Carousel
                : InstagramPublishMediaType.Image;

            return await _publishService.CreateAsync(adminUserId, new InstagramCreatePublishModel
            {
                MediaType = mediaType,
                Caption = caption,
                FileIds = fileIds,
                ShareToFeed = true,
                ScheduledAtUtc = model.ScheduledAtUtc
            });
        }

        private async Task<Product?> LoadProductAsync(int productId) =>
            await _queryRepository.Table<Product>()
                .AsNoTracking()
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.Id == productId && !p.Deleted);

        /// <summary>
        /// Preview first (if any), then gallery images by DisplayOrder. Deduped, capped at IG carousel max.
        /// </summary>
        private static List<int> CollectImageFileIds(Product product)
        {
            var ids = new List<int>();

            if (product.ImagePreviewId is > 0)
            {
                ids.Add(product.ImagePreviewId.Value);
            }

            foreach (var imageId in product.ProductImages
                         .OrderBy(pi => pi.DisplayOrder)
                         .ThenBy(pi => pi.Id)
                         .Select(pi => pi.ImageId)
                         .Where(id => id > 0))
            {
                if (!ids.Contains(imageId))
                {
                    ids.Add(imageId);
                }
            }

            if (ids.Count > MaxShareImages)
            {
                return ids.Take(MaxShareImages).ToList();
            }

            return ids;
        }

        private InstagramProductShareDraftModel BuildDraft(Product product, List<int> fileIds)
        {
            var frontUrl = (_configuration["CoreOrigin:Url"] ?? "https://kidytoy.ir").TrimEnd('/');
            var productUrl = $"{frontUrl}/products/{product.Id}";
            var description = StripHtml(product.ShortDescription);
            if (string.IsNullOrWhiteSpace(description))
            {
                description = StripHtml(product.MetaDescription);
            }

            var captionParts = new List<string> { product.Name.Trim() };
            if (!string.IsNullOrWhiteSpace(description))
            {
                captionParts.Add(Truncate(description.Trim(), 500));
            }

            captionParts.Add(productUrl);

            return new InstagramProductShareDraftModel
            {
                ProductId = product.Id,
                Name = product.Name,
                Caption = Truncate(string.Join("\n\n", captionParts), 2200),
                ImagePreviewId = product.ImagePreviewId,
                FileIds = fileIds,
                ProductUrl = productUrl,
                Published = product.Published
            };
        }

        private static string StripHtml(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            var decoded = WebUtility.HtmlDecode(input);
            var noTags = Regex.Replace(decoded, "<[^>]+>", " ");
            return Regex.Replace(noTags, @"\s+", " ").Trim();
        }

        private static string Truncate(string value, int max)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= max)
            {
                return value;
            }

            return value[..(max - 1)].TrimEnd() + "…";
        }
    }
}
