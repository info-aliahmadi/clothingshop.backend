using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Ai.Core.Models
{
    public class FormatProductDescriptionRequest
    {
        /// <summary>
        /// The current content/draft written by the user.
        /// </summary>
        [Required]
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Optional product name/title for extra context.
        /// </summary>
        public string? ProductName { get; set; }

        /// <summary>
        /// Optional short description if available.
        /// </summary>
        public string? ShortDescription { get; set; }

        /// <summary>
        /// Optional brand name.
        /// </summary>
        public string? Brand { get; set; }

        /// <summary>
        /// Optional category names.
        /// </summary>
        public List<string>? CategoryNames { get; set; }

        /// <summary>
        /// Target output language: "fa" (default) or "en".
        /// </summary>
        public string TargetLanguage { get; set; } = "fa";
    }
}
