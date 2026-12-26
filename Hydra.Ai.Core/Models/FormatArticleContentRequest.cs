using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Ai.Core.Models
{
    public class FormatArticleContentRequest
    {
        /// <summary>
        /// The current content/draft body written by the author.
        /// </summary>
        [Required]
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Optional article subject/title for thematic context.
        /// </summary>
        public string? Subject { get; set; }

        /// <summary>
        /// Optional existing tags.
        /// </summary>
        public List<string>? Tags { get; set; }

        /// <summary>
        /// Optional topic / category names.
        /// </summary>
        public List<string>? Topics { get; set; }

        /// <summary>
        /// Target output language: "fa" (default) or "en".
        /// </summary>
        public string TargetLanguage { get; set; } = "fa";
    }
}
