using Hydra.Socials.Core.Instagram.Domain;

namespace Hydra.Socials.Core.Instagram.Models
{
    public class InstagramCommentModel
    {
        public int Id { get; set; }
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
        public string? MatchedRuleName { get; set; }
    }

    public class InstagramCommentReplyModel
    {
        public string ExternalCommentId { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public class InstagramCommentHideModel
    {
        public string ExternalCommentId { get; set; } = string.Empty;
        public bool Hide { get; set; } = true;
    }

    public class InstagramCommentRuleModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Keyword { get; set; } = string.Empty;
        public InstagramCommentMatchMode MatchMode { get; set; }
        public string MatchModeName { get; set; } = string.Empty;
        public InstagramCommentRuleAction Action { get; set; }
        public string ActionName { get; set; } = string.Empty;
        public string? ReplyTemplate { get; set; }
        public bool IsActive { get; set; }
        public int Priority { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class InstagramCommentRuleUpsertModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Keyword { get; set; } = string.Empty;
        public InstagramCommentMatchMode MatchMode { get; set; } = InstagramCommentMatchMode.Contains;
        public InstagramCommentRuleAction Action { get; set; } = InstagramCommentRuleAction.PublicReply;
        public string? ReplyTemplate { get; set; }
        public bool IsActive { get; set; } = true;
        public int Priority { get; set; }
    }
}
