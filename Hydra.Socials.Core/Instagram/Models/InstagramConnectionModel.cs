namespace Hydra.Socials.Core.Instagram.Models
{
    public class InstagramConnectionModel
    {
        public int Id { get; set; }
        public string InstagramUserId { get; set; } = string.Empty;
        public string? Username { get; set; }
        public string? Name { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public string? FacebookPageId { get; set; }
        public string? FacebookPageName { get; set; }
        public DateTime? TokenExpiresAtUtc { get; set; }
        public string? GrantedScopes { get; set; }
        public int ConnectedByUserId { get; set; }
        public DateTime ConnectedAtUtc { get; set; }
        public bool IsActive { get; set; }
        public bool IsConfigured { get; set; }
        public string AccountTypeHint { get; set; } = "Business";
    }

    public class InstagramOAuthStartModel
    {
        public string AuthorizationUrl { get; set; } = string.Empty;
    }
}
