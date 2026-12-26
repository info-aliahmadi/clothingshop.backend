using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Hydra.Ai.Core.Models
{
    public class ExtractedProductDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("slug")]
        public string? Slug { get; set; }

        [JsonPropertyName("sku")]
        public string? Sku { get; set; }

        [JsonPropertyName("shortDescription")]
        public string? ShortDescription { get; set; }

        [JsonPropertyName("fullDescriptionHtml")]
        public string? FullDescriptionHtml { get; set; }

        [JsonPropertyName("metaTitle")]
        public string? MetaTitle { get; set; }

        [JsonPropertyName("metaDescription")]
        public string? MetaDescription { get; set; }

        [JsonPropertyName("metaKeywords")]
        public string? MetaKeywords { get; set; }

        [JsonPropertyName("suggestedPrice")]
        public decimal? SuggestedPrice { get; set; }

        [JsonPropertyName("brand")]
        public string? Brand { get; set; }

        [JsonPropertyName("matchedCategoryNames")]
        public List<string>? MatchedCategoryNames { get; set; }

        [JsonPropertyName("matchedAgeKey")]
        public string? MatchedAgeKey { get; set; }

        [JsonPropertyName("safetyAdvisories")]
        public List<string>? SafetyAdvisories { get; set; }

        [JsonPropertyName("imageUrls")]
        public List<string>? ImageUrls { get; set; }
    }
}
