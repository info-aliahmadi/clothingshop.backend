using System.Collections.Generic;

namespace Hydra.Ai.Core.Models
{
    public class ArticleSeoResultModel
    {
        public string MetaTitle { get; set; } = string.Empty;

        public string MetaDescription { get; set; } = string.Empty;

        public string MetaKeywords { get; set; } = string.Empty;

        public List<string>? Suggestions { get; set; }
    }
}
