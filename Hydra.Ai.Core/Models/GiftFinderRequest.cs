namespace Hydra.Ai.Core.Models
{
    public class GiftFinderRequest
    {
        /// <summary>
        /// Customer's natural language gift query, e.g. "Gift for a 4-year-old who loves cars and building things"
        /// </summary>
        public string Query { get; set; } = string.Empty;

        /// <summary>
        /// Optional exact age in months if known (e.g. 18 for 1.5yo)
        /// </summary>
        public int? ChildAgeMonths { get; set; }

        /// <summary>
        /// Optional explicit age range attribute key (e.g. "3-5y", "5-8y") matching AttributeType.AgeRange
        /// </summary>
        public string? AgeRangeKey { get; set; }

        /// <summary>
        /// Optional preferred Style attribute keys matching AttributeType.Style
        /// </summary>
        public List<string>? PreferredGrowthAreaKeys { get; set; }

        /// <summary>
        /// Optional minimum budget limit
        /// </summary>
        public decimal? MinPrice { get; set; }

        /// <summary>
        /// Optional maximum budget limit
        /// </summary>
        public decimal? MaxPrice { get; set; }

        /// <summary>
        /// Optional preferred category IDs
        /// </summary>
        public List<int>? PreferredCategoryIds { get; set; }

        /// <summary>
        /// Desired language code for AI explanations: "auto", "en", "fa", or "ar"
        /// </summary>
        public string? Language { get; set; } = "auto";

        /// <summary>
        /// Maximum number of recommendations to return (defaults to 6, max 12)
        /// </summary>
        public int Take { get; set; } = 6;
    }
}
