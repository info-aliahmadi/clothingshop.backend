namespace Hydra.Cms.Core.Models
{
    /// <summary>
    /// Lightweight CMS page row for storefront sitemap generation.
    /// </summary>
    public class PageSitemapItemModel
    {
        public int Id { get; set; }

        /// <summary>
        /// URL slug (PageTitle).
        /// </summary>
        public string PageTitle { get; set; } = string.Empty;

        public DateTime? EditDate { get; set; }

        public DateTime RegisterDate { get; set; }
    }
}
