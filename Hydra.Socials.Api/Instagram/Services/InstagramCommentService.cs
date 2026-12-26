using System.Text.Json;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Socials.Core.Instagram.Domain;
using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models;
using Hydra.Socials.Core.Instagram.Models.Graph;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramCommentService : IInstagramCommentService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IInstagramGraphClient _graphClient;
        private readonly InstagramTokenProtector _tokenProtector;
        private readonly ILogger<InstagramCommentService> _logger;

        public InstagramCommentService(
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IInstagramGraphClient graphClient,
            InstagramTokenProtector tokenProtector,
            ILogger<InstagramCommentService> logger)
        {
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _graphClient = graphClient;
            _tokenProtector = tokenProtector;
            _logger = logger;
        }

        public async Task<Result<List<InstagramCommentModel>>> GetCommentsAsync(string? mediaId = null, int take = 50)
        {
            var result = new Result<List<InstagramCommentModel>>();
            var connection = await GetActiveConnectionAsync();
            if (connection == null)
            {
                result.Data = [];
                return result;
            }

            var capped = Math.Clamp(take, 1, 200);
            var query = _queryRepository.Table<InstagramComment>()
                .AsNoTracking()
                .Include(x => x.MatchedRule)
                .Where(x => x.ConnectionId == connection.Id);

            if (!string.IsNullOrWhiteSpace(mediaId))
            {
                query = query.Where(x => x.MediaId == mediaId);
            }

            var items = await query
                .OrderByDescending(x => x.CommentedAtUtc)
                .Take(capped)
                .ToListAsync();

            result.Data = items.Select(MapComment).ToList();
            return result;
        }

        public async Task<Result> SyncRecentCommentsAsync(int mediaLimit = 10)
        {
            var result = new Result();
            var connection = await GetActiveConnectionTrackedAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Instagram account is not connected.";
                return result;
            }

            var token = ResolveAccessToken(connection);
            var media = await _graphClient.GetUserMediaAsync(connection.InstagramUserId, token, Math.Clamp(mediaLimit, 1, 25));
            foreach (var item in media.Where(m => !string.IsNullOrWhiteSpace(m.Id)))
            {
                await SyncMediaCommentsAsync(connection, item.Id!, token, applyRules: true);
            }

            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public Task SyncDueAsync() => SyncRecentCommentsAsync(8);

        public async Task ProcessWebhookPayloadAsync(string rawBody)
        {
            using var doc = JsonDocument.Parse(rawBody);
            if (!doc.RootElement.TryGetProperty("object", out var objectEl) ||
                !string.Equals(objectEl.GetString(), "instagram", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!doc.RootElement.TryGetProperty("entry", out var entries) ||
                entries.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (var entry in entries.EnumerateArray())
            {
                var igAccountId = entry.TryGetProperty("id", out var idEl) ? idEl.GetString() : null;
                if (string.IsNullOrWhiteSpace(igAccountId))
                {
                    continue;
                }

                var connection = await _queryRepository.Table<InstagramConnection>()
                    .FirstOrDefaultAsync(x => x.IsActive && x.InstagramUserId == igAccountId);
                if (connection == null)
                {
                    continue;
                }

                if (!entry.TryGetProperty("changes", out var changes) ||
                    changes.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                var token = ResolveAccessToken(connection);
                foreach (var change in changes.EnumerateArray())
                {
                    var field = change.TryGetProperty("field", out var fieldEl) ? fieldEl.GetString() : null;
                    if (!string.Equals(field, "comments", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (!change.TryGetProperty("value", out var value))
                    {
                        continue;
                    }

                    var mediaId = value.TryGetProperty("media", out var media) && media.TryGetProperty("id", out var mid)
                        ? mid.GetString()
                        : (value.TryGetProperty("media_id", out var mid2) ? mid2.GetString() : null);

                    var commentId = value.TryGetProperty("id", out var cid)
                        ? cid.GetString()
                        : (value.TryGetProperty("comment_id", out var cid2) ? cid2.GetString() : null);

                    if (string.IsNullOrWhiteSpace(mediaId))
                    {
                        continue;
                    }

                    // Prefer full sync for the media so we get username/fields consistently
                    await SyncMediaCommentsAsync(connection, mediaId, token, applyRules: true);

                    // If webhook only carried a comment id and sync missed it, upsert from payload
                    if (!string.IsNullOrWhiteSpace(commentId))
                    {
                        var text = value.TryGetProperty("text", out var textEl) ? textEl.GetString() : null;
                        var graph = new InstagramGraphComment
                        {
                            Id = commentId,
                            Text = text,
                            Username = value.TryGetProperty("from", out var from) && from.TryGetProperty("username", out var un)
                                ? un.GetString()
                                : null,
                            From = value.TryGetProperty("from", out var from2)
                                ? new InstagramCommentFrom
                                {
                                    Id = from2.TryGetProperty("id", out var fid) ? fid.GetString() : null,
                                    Username = from2.TryGetProperty("username", out var fun) ? fun.GetString() : null
                                }
                                : null
                        };
                        await UpsertCommentAsync(connection, mediaId, graph, applyRules: true);
                    }
                }
            }

            await _commandRepository.SaveChangesAsync();
        }

        public async Task<Result> ReplyAsync(InstagramCommentReplyModel model)
        {
            var result = new Result();
            if (string.IsNullOrWhiteSpace(model.ExternalCommentId) || string.IsNullOrWhiteSpace(model.Message))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Comment id and message are required.";
                return result;
            }

            var connection = await GetActiveConnectionTrackedAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Instagram account is not connected.";
                return result;
            }

            var token = ResolveAccessToken(connection);
            var send = await _graphClient.ReplyToCommentAsync(
                model.ExternalCommentId, token, model.Message.Trim());
            if (!send.Succeeded)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = send.ErrorMessage ?? "Failed to reply.";
                return result;
            }

            var comment = await _queryRepository.Table<InstagramComment>()
                .FirstOrDefaultAsync(x => x.ExternalCommentId == model.ExternalCommentId);
            if (comment != null)
            {
                comment.HasPublicReply = true;
                comment.UpdatedAtUtc = DateTime.UtcNow;
                await _commandRepository.SaveChangesAsync();
            }

            return result;
        }

        public async Task<Result> PrivateReplyAsync(InstagramCommentReplyModel model)
        {
            var result = new Result();
            if (string.IsNullOrWhiteSpace(model.ExternalCommentId) || string.IsNullOrWhiteSpace(model.Message))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Comment id and message are required.";
                return result;
            }

            var connection = await GetActiveConnectionTrackedAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Instagram account is not connected.";
                return result;
            }

            var existing = await _queryRepository.Table<InstagramComment>()
                .FirstOrDefaultAsync(x => x.ExternalCommentId == model.ExternalCommentId);
            if (existing?.PrivateReplySent == true)
            {
                result.Status = ResultStatusEnum.IsNotAllowed;
                result.Message = "A private reply was already sent for this comment (Meta allows only one).";
                return result;
            }

            var token = ResolveAccessToken(connection);
            var send = await _graphClient.PrivateReplyToCommentAsync(
                connection.InstagramUserId, token, model.ExternalCommentId, model.Message.Trim());
            if (!send.Succeeded)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = send.ErrorMessage ?? "Failed to send private reply.";
                return result;
            }

            if (existing != null)
            {
                existing.PrivateReplySent = true;
                existing.UpdatedAtUtc = DateTime.UtcNow;
                await _commandRepository.SaveChangesAsync();
            }

            return result;
        }

        public async Task<Result> HideAsync(InstagramCommentHideModel model)
        {
            var result = new Result();
            if (string.IsNullOrWhiteSpace(model.ExternalCommentId))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                return result;
            }

            var connection = await GetActiveConnectionTrackedAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Instagram account is not connected.";
                return result;
            }

            var token = ResolveAccessToken(connection);
            var send = await _graphClient.HideCommentAsync(model.ExternalCommentId, token, model.Hide);
            if (!send.Succeeded)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = send.ErrorMessage ?? "Failed to update comment visibility.";
                return result;
            }

            var comment = await _queryRepository.Table<InstagramComment>()
                .FirstOrDefaultAsync(x => x.ExternalCommentId == model.ExternalCommentId);
            if (comment != null)
            {
                comment.IsHidden = model.Hide;
                comment.UpdatedAtUtc = DateTime.UtcNow;
                await _commandRepository.SaveChangesAsync();
            }

            return result;
        }

        public async Task<Result> DeleteAsync(string externalCommentId)
        {
            var result = new Result();
            if (string.IsNullOrWhiteSpace(externalCommentId))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                return result;
            }

            var connection = await GetActiveConnectionTrackedAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Instagram account is not connected.";
                return result;
            }

            var token = ResolveAccessToken(connection);
            var send = await _graphClient.DeleteCommentAsync(externalCommentId, token);
            if (!send.Succeeded)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = send.ErrorMessage ?? "Failed to delete comment.";
                return result;
            }

            var comment = await _queryRepository.Table<InstagramComment>()
                .FirstOrDefaultAsync(x => x.ExternalCommentId == externalCommentId);
            if (comment != null)
            {
                _commandRepository.Delete(comment);
                await _commandRepository.SaveChangesAsync();
            }

            return result;
        }

        public async Task<Result<List<InstagramCommentRuleModel>>> GetRulesAsync()
        {
            var result = new Result<List<InstagramCommentRuleModel>>();
            var connection = await GetActiveConnectionAsync();
            if (connection == null)
            {
                result.Data = [];
                return result;
            }

            var rules = await _queryRepository.Table<InstagramCommentRule>()
                .AsNoTracking()
                .Where(x => x.ConnectionId == connection.Id)
                .OrderBy(x => x.Priority)
                .ThenBy(x => x.Id)
                .ToListAsync();

            result.Data = rules.Select(MapRule).ToList();
            return result;
        }

        public async Task<Result<InstagramCommentRuleModel>> UpsertRuleAsync(InstagramCommentRuleUpsertModel model)
        {
            var result = new Result<InstagramCommentRuleModel>();
            var connection = await GetActiveConnectionTrackedAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Instagram account is not connected.";
                return result;
            }

            if (string.IsNullOrWhiteSpace(model.Name) || string.IsNullOrWhiteSpace(model.Keyword))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Name and keyword are required.";
                return result;
            }

            if (model.Action is InstagramCommentRuleAction.PublicReply
                    or InstagramCommentRuleAction.PrivateReply
                    or InstagramCommentRuleAction.PublicThenPrivate
                && string.IsNullOrWhiteSpace(model.ReplyTemplate))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Reply template is required for reply actions.";
                return result;
            }

            InstagramCommentRule entity;
            var now = DateTime.UtcNow;
            if (model.Id > 0)
            {
                var existingRule = await _queryRepository.Table<InstagramCommentRule>()
                    .FirstOrDefaultAsync(x => x.Id == model.Id && x.ConnectionId == connection.Id);
                if (existingRule == null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    return result;
                }

                entity = existingRule;
            }
            else
            {
                entity = new InstagramCommentRule
                {
                    ConnectionId = connection.Id,
                    CreatedAtUtc = now
                };
                await _commandRepository.InsertAsync(entity);
            }

            entity.Name = model.Name.Trim();
            entity.Keyword = model.Keyword.Trim();
            entity.MatchMode = model.MatchMode;
            entity.Action = model.Action;
            entity.ReplyTemplate = Truncate(model.ReplyTemplate?.Trim(), 1000);
            entity.IsActive = model.IsActive;
            entity.Priority = model.Priority;
            entity.UpdatedAtUtc = now;

            await _commandRepository.SaveChangesAsync();
            result.Data = MapRule(entity);
            return result;
        }

        public async Task<Result> DeleteRuleAsync(int ruleId)
        {
            var result = new Result();
            var connection = await GetActiveConnectionAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                return result;
            }

            var rule = await _queryRepository.Table<InstagramCommentRule>()
                .FirstOrDefaultAsync(x => x.Id == ruleId && x.ConnectionId == connection.Id);
            if (rule == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                return result;
            }

            _commandRepository.Delete(rule);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        private async Task SyncMediaCommentsAsync(
            InstagramConnection connection,
            string mediaId,
            string token,
            bool applyRules)
        {
            var comments = await _graphClient.GetMediaCommentsAsync(mediaId, token, 50);
            foreach (var c in comments.Where(x => !string.IsNullOrWhiteSpace(x.Id)))
            {
                await UpsertCommentAsync(connection, mediaId, c, applyRules);
            }
        }

        private async Task UpsertCommentAsync(
            InstagramConnection connection,
            string mediaId,
            InstagramGraphComment graph,
            bool applyRules)
        {
            if (string.IsNullOrWhiteSpace(graph.Id))
            {
                return;
            }

            var existing = await _queryRepository.Table<InstagramComment>()
                .FirstOrDefaultAsync(x => x.ExternalCommentId == graph.Id);

            var commentedAt = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(graph.Timestamp) &&
                DateTime.TryParse(graph.Timestamp, null, System.Globalization.DateTimeStyles.RoundtripKind, out var parsed))
            {
                commentedAt = parsed.ToUniversalTime();
            }

            var isNew = existing == null;
            if (existing == null)
            {
                existing = new InstagramComment
                {
                    ConnectionId = connection.Id,
                    ExternalCommentId = graph.Id,
                    MediaId = mediaId,
                    CreatedAtUtc = DateTime.UtcNow
                };
                await _commandRepository.InsertAsync(existing);
            }

            existing.MediaId = mediaId;
            existing.ParentCommentId = graph.ParentId;
            existing.Text = Truncate(graph.Text, 2200);
            existing.FromIgSid = graph.From?.Id;
            existing.FromUsername = graph.From?.Username ?? graph.Username;
            existing.CommentedAtUtc = commentedAt;
            existing.IsHidden = graph.Hidden == true;
            existing.IsFromOwner = string.Equals(existing.FromIgSid, connection.InstagramUserId, StringComparison.Ordinal);
            existing.UpdatedAtUtc = DateTime.UtcNow;

            if (isNew && applyRules && !existing.IsFromOwner)
            {
                await ApplyRulesAsync(connection, existing);
            }
        }

        private async Task ApplyRulesAsync(InstagramConnection connection, InstagramComment comment)
        {
            if (string.IsNullOrWhiteSpace(comment.Text))
            {
                return;
            }

            var rules = await _queryRepository.Table<InstagramCommentRule>()
                .Where(x => x.ConnectionId == connection.Id && x.IsActive)
                .OrderBy(x => x.Priority)
                .ThenBy(x => x.Id)
                .ToListAsync();

            var matched = rules.FirstOrDefault(r => Matches(r, comment.Text!));
            if (matched == null)
            {
                return;
            }

            comment.MatchedRuleId = matched.Id;
            var token = ResolveAccessToken(connection);
            var template = matched.ReplyTemplate?.Trim() ?? string.Empty;

            try
            {
                switch (matched.Action)
                {
                    case InstagramCommentRuleAction.Hide:
                        {
                            var hide = await _graphClient.HideCommentAsync(comment.ExternalCommentId, token, true);
                            if (hide.Succeeded)
                            {
                                comment.IsHidden = true;
                            }

                            break;
                        }
                    case InstagramCommentRuleAction.PublicReply:
                        if (!string.IsNullOrWhiteSpace(template) && !comment.HasPublicReply)
                        {
                            var reply = await _graphClient.ReplyToCommentAsync(comment.ExternalCommentId, token, template);
                            if (reply.Succeeded)
                            {
                                comment.HasPublicReply = true;
                            }
                        }

                        break;
                    case InstagramCommentRuleAction.PrivateReply:
                        if (!string.IsNullOrWhiteSpace(template) && !comment.PrivateReplySent)
                        {
                            var priv = await _graphClient.PrivateReplyToCommentAsync(
                                connection.InstagramUserId, token, comment.ExternalCommentId, template);
                            if (priv.Succeeded)
                            {
                                comment.PrivateReplySent = true;
                            }
                        }

                        break;
                    case InstagramCommentRuleAction.PublicThenPrivate:
                        if (!string.IsNullOrWhiteSpace(template))
                        {
                            if (!comment.HasPublicReply)
                            {
                                var reply = await _graphClient.ReplyToCommentAsync(comment.ExternalCommentId, token, template);
                                if (reply.Succeeded)
                                {
                                    comment.HasPublicReply = true;
                                }
                            }

                            if (!comment.PrivateReplySent)
                            {
                                var priv = await _graphClient.PrivateReplyToCommentAsync(
                                    connection.InstagramUserId, token, comment.ExternalCommentId, template);
                                if (priv.Succeeded)
                                {
                                    comment.PrivateReplySent = true;
                                }
                            }
                        }

                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed applying comment rule {RuleId} to {CommentId}", matched.Id, comment.ExternalCommentId);
            }
        }

        private static bool Matches(InstagramCommentRule rule, string text)
        {
            var hay = text.Trim();
            var needle = rule.Keyword.Trim();
            if (needle.Length == 0)
            {
                return false;
            }

            return rule.MatchMode switch
            {
                InstagramCommentMatchMode.Equals =>
                    string.Equals(hay, needle, StringComparison.OrdinalIgnoreCase),
                InstagramCommentMatchMode.StartsWith =>
                    hay.StartsWith(needle, StringComparison.OrdinalIgnoreCase),
                _ => hay.Contains(needle, StringComparison.OrdinalIgnoreCase)
            };
        }

        private string ResolveAccessToken(InstagramConnection connection)
        {
            if (!string.IsNullOrWhiteSpace(connection.EncryptedPageAccessToken))
            {
                return _tokenProtector.Unprotect(connection.EncryptedPageAccessToken);
            }

            return _tokenProtector.Unprotect(connection.EncryptedAccessToken);
        }

        private async Task<InstagramConnection?> GetActiveConnectionAsync() =>
            await _queryRepository.Table<InstagramConnection>()
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.ConnectedAtUtc)
                .FirstOrDefaultAsync();

        private async Task<InstagramConnection?> GetActiveConnectionTrackedAsync() =>
            await _queryRepository.Table<InstagramConnection>()
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.ConnectedAtUtc)
                .FirstOrDefaultAsync();

        private static InstagramCommentModel MapComment(InstagramComment c) => new()
        {
            Id = c.Id,
            ExternalCommentId = c.ExternalCommentId,
            MediaId = c.MediaId,
            ParentCommentId = c.ParentCommentId,
            Text = c.Text,
            FromIgSid = c.FromIgSid,
            FromUsername = c.FromUsername,
            CommentedAtUtc = c.CommentedAtUtc,
            IsHidden = c.IsHidden,
            IsFromOwner = c.IsFromOwner,
            HasPublicReply = c.HasPublicReply,
            PrivateReplySent = c.PrivateReplySent,
            MatchedRuleId = c.MatchedRuleId,
            MatchedRuleName = c.MatchedRule?.Name
        };

        private static InstagramCommentRuleModel MapRule(InstagramCommentRule r) => new()
        {
            Id = r.Id,
            Name = r.Name,
            Keyword = r.Keyword,
            MatchMode = r.MatchMode,
            MatchModeName = r.MatchMode.ToString(),
            Action = r.Action,
            ActionName = r.Action.ToString(),
            ReplyTemplate = r.ReplyTemplate,
            IsActive = r.IsActive,
            Priority = r.Priority,
            CreatedAtUtc = r.CreatedAtUtc
        };

        private static string? Truncate(string? value, int max) =>
            string.IsNullOrEmpty(value) ? value : value.Length <= max ? value : value[..max];
    }
}
