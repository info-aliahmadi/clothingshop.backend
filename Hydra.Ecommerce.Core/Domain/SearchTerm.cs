using Hydra.Kernel.Data;

namespace Hydra.Ecommerce.Core.Domain;

public class SearchTerm : BaseEntity<int>
{
    public string Keyword { get; set; } = string.Empty;

    public int Count { get; set; }

    public DateTime LastSearchedOnUtc { get; set; } = DateTime.UtcNow;

    public long LastResultCount { get; set; }

    public bool HasResults => LastResultCount > 0;
}