namespace Hydra.Search.Api.Models
{
    public class GlobalSearchResponse
    {
        public List<SearchSectionDto> Sections { get; set; } = new();
    }

    public class SearchSectionDto
    {
        public string Type { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public List<SearchHitDto> Hits { get; set; } = new();
    }

    public class SearchHitDto
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Subtitle { get; set; }
        public string Href { get; set; } = string.Empty;
    }
}
