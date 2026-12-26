using Hydra.Kernel.Data;

namespace Hydra.Socials.Core.Instagram.Domain
{
    public class InstagramConnection : BaseEntity<int>
    {
        public string InstagramUserId { get; set; } = string.Empty;
        public string? Username { get; set; }
        public string? Name { get; set; }
        public string? ProfilePictureUrl { get; set; }
        public string? FacebookPageId { get; set; }
        public string? FacebookPageName { get; set; }
        public string EncryptedAccessToken { get; set; } = string.Empty;
        public string? EncryptedPageAccessToken { get; set; }
        public DateTime? TokenExpiresAtUtc { get; set; }
        public string? GrantedScopes { get; set; }
        public int ConnectedByUserId { get; set; }
        public DateTime ConnectedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
        public bool IsActive { get; set; } = true;

        public List<InstagramConversation> Conversations { get; set; } = [];
    }
}
