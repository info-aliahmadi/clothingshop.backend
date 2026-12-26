using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Ai.Core.Models
{
    public class ProductSeoRequest
    {
        /// <summary>
        /// The product name/title.
        /// </summary>
        [Required]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Short description or summary of the product.
        /// </summary>
        public string? ShortDescription { get; set; }

        /// <summary>
        /// Full product description or details.
        /// </summary>
        public string? FullDescription { get; set; }

        /// <summary>
        /// Brand or manufacturer name if available.
        /// </summary>
        public string? Brand { get; set; }

        /// <summary>
        /// Category names the product belongs to.
        /// </summary>
        public List<string>? CategoryNames { get; set; }

        /// <summary>
        /// Target output language: "fa" (default) or "en".
        /// </summary>
        public string TargetLanguage { get; set; } = "fa";
    }
}
