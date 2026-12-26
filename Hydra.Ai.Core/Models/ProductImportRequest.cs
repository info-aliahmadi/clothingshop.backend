using System.ComponentModel.DataAnnotations;

namespace Hydra.Ai.Core.Models
{
    public class ProductImportRequest
    {
        /// <summary>
        /// The public web URL of the product page to scrape and import.
        /// </summary>
        [Required]
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Desired output language for title and descriptions: "fa" (Persian, default), "en" (English), or "auto".
        /// </summary>
        public string TargetLanguage { get; set; } = "fa";

        /// <summary>
        /// Maximum number of product images to download and attach (1 to 10, default 5).
        /// </summary>
        public int MaxImages { get; set; } = 5;

        /// <summary>
        /// Whether to automatically download extracted images into the store media library.
        /// </summary>
        public bool AutoDownloadImages { get; set; } = true;

        /// <summary>
        /// When true, focuses extraction on content enhancement (Summary, HTML Description, SEO tags)
        /// and skips media downloads.
        /// </summary>
        public bool OnlyContentAndSeo { get; set; } = true;
    }
}
