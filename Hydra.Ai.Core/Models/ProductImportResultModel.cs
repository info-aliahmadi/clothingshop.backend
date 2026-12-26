using System.Collections.Generic;
using Hydra.Product.Core.Models;

namespace Hydra.Ai.Core.Models
{
    public class ProductImportResultModel
    {
        /// <summary>
        /// Fully populated ProductModel ready for admin review or direct persistence.
        /// </summary>
        public ProductModel Product { get; set; } = new();

        /// <summary>
        /// Source URL where the product was scraped from.
        /// </summary>
        public string SourceUrl { get; set; } = string.Empty;

        /// <summary>
        /// Brand/Manufacturer extracted from the page if any.
        /// </summary>
        public string? ExtractedBrand { get; set; }

        /// <summary>
        /// Original price detected on the source page if any.
        /// </summary>
        public decimal? ExtractedPrice { get; set; }

        /// <summary>
        /// Human-readable summary of image downloading results (e.g., "Extracted 4 images, uploaded 4").
        /// </summary>
        public string ImageDownloadStatus { get; set; } = string.Empty;

        /// <summary>
        /// Non-fatal warnings encountered during import (e.g. image fetch failures).
        /// </summary>
        public List<string> Warnings { get; set; } = new();

        /// <summary>
        /// Raw description and specifications extracted from the destination page before AI improvement.
        /// </summary>
        public string? RawExtractedDescription { get; set; }
    }
}
