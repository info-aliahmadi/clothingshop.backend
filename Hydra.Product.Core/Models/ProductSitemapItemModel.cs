namespace Hydra.Product.Core.Models
{
    /// <summary>
    /// Lightweight product row for storefront sitemap generation.
    /// </summary>
    public class ProductSitemapItemModel
    {
        public int Id { get; set; }

        public string Slug { get; set; } = string.Empty;

        public DateTime? UpdatedOnUtc { get; set; }
    }
}
