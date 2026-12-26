using Hydra.Kernel.Data;

namespace Hydra.Socials.Core.Instagram.Domain
{
    public class InstagramCommentRule : BaseEntity<int>
    {
        public int ConnectionId { get; set; }
        public InstagramConnection Connection { get; set; } = null!;

        public string Name { get; set; } = string.Empty;
        public string Keyword { get; set; } = string.Empty;
        public InstagramCommentMatchMode MatchMode { get; set; } = InstagramCommentMatchMode.Contains;
        public InstagramCommentRuleAction Action { get; set; } = InstagramCommentRuleAction.PublicReply;
        public string? ReplyTemplate { get; set; }
        public bool IsActive { get; set; } = true;
        public int Priority { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }

    public enum InstagramCommentMatchMode
    {
        Contains = 0,
        Equals = 1,
        StartsWith = 2
    }

    public enum InstagramCommentRuleAction
    {
        /// <summary>Public reply on the comment thread.</summary>
        PublicReply = 0,

        /// <summary>One-time private reply (DM) via comment_id — Meta allows once per comment.</summary>
        PrivateReply = 1,

        /// <summary>Hide the comment.</summary>
        Hide = 2,

        /// <summary>Public reply then private reply (best-effort).</summary>
        PublicThenPrivate = 3
    }
}
