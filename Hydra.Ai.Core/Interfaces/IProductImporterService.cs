using System.Threading;
using System.Threading.Tasks;
using Hydra.Ai.Core.Models;
using Hydra.Kernel.GeneralModels;

namespace Hydra.Ai.Core.Interfaces
{
    public interface IProductImporterService
    {
        /// <summary>
        /// Fetches content from an external product URL, extracts structured product metadata using LLM,
        /// downloads images into the store media library, and returns a populated ProductModel.
        /// </summary>
        Task<Result<ProductImportResultModel>> ExtractFromUrlAsync(
            int userId,
            ProductImportRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Generates search-optimized meta title, meta description, and keywords
        /// based on product title, descriptions, category, and brand.
        /// </summary>
        Task<Result<ProductSeoResultModel>> GenerateProductSeoAsync(
            ProductSeoRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Formats, enhances, and structures user-written product description into professional
        /// rich HTML e-commerce content matching the URL extractor's schema and design.
        /// </summary>
        Task<Result<FormatProductDescriptionResultModel>> FormatProductDescriptionAsync(
            FormatProductDescriptionRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Formats, enhances, and structures user-written article body into engaging,
        /// high-quality, rich HTML editorial article with headings, takeaways, and tags.
        /// </summary>
        Task<Result<FormatArticleContentResultModel>> FormatArticleContentAsync(
            FormatArticleContentRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Generates search-optimized meta title, meta description, and keywords
        /// based on article subject, content, tags, and topics.
        /// </summary>
        Task<Result<ArticleSeoResultModel>> GenerateArticleSeoAsync(
            ArticleSeoRequest request,
            CancellationToken cancellationToken = default);
    }
}
