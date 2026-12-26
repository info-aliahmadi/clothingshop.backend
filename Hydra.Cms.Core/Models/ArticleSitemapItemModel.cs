namespace Hydra.Cms.Core.Models
{
    /// <summary>
    /// Lightweight CMS article row for storefront sitemap generation.
    /// </summary>
    public class ArticleSitemapItemModel
    {
        public int Id { get; set; }

        public string Subject { get; set; } = string.Empty;

        public DateTime PublishDate { get; set; }

        public DateTime? EditDate { get; set; }

        public DateTime RegisterDate { get; set; }
    }
}
