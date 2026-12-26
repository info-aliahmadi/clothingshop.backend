namespace Hydra.Socials.Core.Instagram.Configuration
{
    public class InstagramOptions
    {
        public const string SectionName = "Socials:Instagram";

        public string AppId { get; set; } = string.Empty;
        public string AppSecret { get; set; } = string.Empty;

        /// <summary>
        /// Backend OAuth callback URL registered in the Meta app.
        /// </summary>
        public string RedirectUri { get; set; } = string.Empty;

        public string GraphApiVersion { get; set; } = "v21.0";

        public string WebhookVerifyToken { get; set; } = string.Empty;

        /// <summary>
        /// Comma-separated or array of OAuth scopes.
        /// </summary>
        public string[] Scopes { get; set; } =
        [
            "instagram_basic",
            "instagram_manage_messages",
            "instagram_content_publish",
            "instagram_manage_comments",
            "instagram_manage_insights",
            "pages_show_list",
            "pages_read_engagement",
            "pages_manage_metadata",
            "business_management"
        ];

        public bool RequireFacebookPage { get; set; } = true;

        /// <summary>
        /// Hint only (Business / Creator). Connection still validates via Graph API.
        /// </summary>
        public string AccountTypeHint { get; set; } = "Business";

        /// <summary>
        /// Frontend path after OAuth (appended to CoreOrigin:Url).
        /// </summary>
        public string FrontendReturnPath { get; set; } = "/dashboard/instagram/connection";

        /// <summary>
        /// Public HTTPS base URL Instagram can fetch media from (no trailing slash).
        /// Example: https://api.kidytoy.ir
        /// </summary>
        public string PublicMediaBaseUrl { get; set; } = string.Empty;

        /// <summary>
        /// Max seconds to wait for container processing (Reels).
        /// </summary>
        public int ContainerPollTimeoutSeconds { get; set; } = 300;

        public int ContainerPollIntervalSeconds { get; set; } = 5;
    }
}
