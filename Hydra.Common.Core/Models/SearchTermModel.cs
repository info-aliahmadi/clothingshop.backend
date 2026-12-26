namespace Hydra.Common.Core.Models
{
    public class SearchTermModel
    {
        public int Id { get; set; }

        public string Keyword { get; set; } = string.Empty;

        public int Count { get; set; }

        public DateTime LastSearchedOnUtc { get; set; }

        public long LastResultCount { get; set; }

        public bool HasResults => LastResultCount > 0;
    }
}