using Hydra.Kernel.Data;

namespace Hydra.Socials.Core.Instagram.Domain
{
    public class InstagramComment : BaseEntity<int>
    {
        public int ConnectionId { get; set; }
        public InstagramConnection Connection { get; set; } = null!;

        public string ExternalCommentId { get; set; } = string.Empty;
        public string MediaId { get; set; } = string.Empty;
        public string? ParentCommentId { get; set; }
        public string? Text { get; set; }
        public string? FromIgSid { get; set; }
        public string? FromUsername { get; set; }
        public DateTime CommentedAtUtc { get; set; }
        public bool IsHidden { get; set; }
        public bool IsFromOwner { get; set; }
        public bool HasPublicReply { get; set; }
        public bool PrivateReplySent { get; set; }
        public int? MatchedRuleId { get; set; }
        public InstagramCommentRule? MatchedRule { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }
}
