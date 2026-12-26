namespace Hydra.Ai.Core.Models
{
    public class FormatProductDescriptionResultModel
    {
        /// <summary>
        /// Formatted, enhanced rich HTML description structured with headings, bullet points, and clean paragraphs.
        /// </summary>
        public string FormattedDescription { get; set; } = string.Empty;

        /// <summary>
        /// Optional short 1-2 sentence hook/summary derived from the content.
        /// </summary>
        public string? ShortDescription { get; set; }
    }
}
