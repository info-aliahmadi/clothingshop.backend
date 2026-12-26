using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Socials.Core.Instagram.Configuration;
using Hydra.Socials.Core.Instagram.Domain;
using Hydra.Socials.Core.Instagram.Interfaces;
using Hydra.Socials.Core.Instagram.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramMessagingService : IInstagramMessagingService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IInstagramGraphClient _graphClient;
        private readonly InstagramTokenProtector _tokenProtector;
        private readonly InstagramOptions _options;
        private readonly ILogger<InstagramMessagingService> _logger;

        public InstagramMessagingService(
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IInstagramGraphClient graphClient,
            InstagramTokenProtector tokenProtector,
            IOptions<InstagramOptions> options,
            ILogger<InstagramMessagingService> logger)
        {
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _graphClient = graphClient;
            _tokenProtector = tokenProtector;
            _options = options.Value;
            _logger = logger;
        }

        public async Task<Result<List<InstagramConversationModel>>> GetConversationsAsync()
        {
            var result = new Result<List<InstagramConversationModel>>();
            var connection = await GetActiveConnectionAsync();
            if (connection == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Instagram account is not connected.";
                result.Data = [];
                return result;
            }

            var items = await _queryRepository.Table<InstagramConversation>()
                .AsNoTracking()
                .Where(x => x.ConnectionId == connection.Id)
                .OrderByDescending(x => x.LastMessageAtUtc)
                .Select(x => new InstagramConversationModel
                {
                    Id = x.Id,
                    ParticipantIgSid = x.ParticipantIgSid,
                    ParticipantUsername = x.ParticipantUsername,
                    ParticipantName = x.ParticipantName,
                    ParticipantProfilePictureUrl = x.ParticipantProfilePictureUrl,
                    LastMessagePreview = x.LastMessagePreview,
                    LastMessageAtUtc = x.LastMessageAtUtc,
                    LastMessageFromCustomer = x.LastMessageFromCustomer,
                    UnreadCount = x.UnreadCount
                })
                .ToListAsync();

            result.Data = items;
            return result;
        }

        public async Task<Result<InstagramConversationDetailModel>> GetConversationDetailAsync(int conversationId)
        {
            var result = new Result<InstagramConversationDetailModel>();
            var conversation = await _queryRepository.Table<InstagramConversation>()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == conversationId);

            if (conversation == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Conversation not found.";
                return result;
            }

            var messages = await _queryRepository.Table<InstagramMessage>()
                .AsNoTracking()
                .Where(m => m.ConversationId == conversationId)
                .OrderBy(m => m.SentAtUtc)
                .ToListAsync();

            result.Data = new InstagramConversationDetailModel
            {
                Conversation = MapConversation(conversation),
                Messages = messages.Select(MapMessage).ToList()
            };
            return result;
        }

        public async Task<Result> MarkConversationReadAsync(int conversationId)
        {
            var result = new Result();
            var conversation = await _queryRepository.Table<InstagramConversation>()
                .Include(x => x.Messages)
                .FirstOrDefaultAsync(x => x.Id == conversationId);

            if (conversation == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                return result;
            }

            conversation.UnreadCount = 0;
            conversation.UpdatedAtUtc = DateTime.UtcNow;
            foreach (var message in conversation.Messages.Where(m =>
                         m.Direction == InstagramMessageDirection.Inbound && !m.IsRead))
            {
                message.IsRead = true;
            }

            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result<int>> GetUnreadCountAsync()
        {
            var result = new Result<int>();
            var connection = await GetActiveConnectionAsync();
            if (connection == null)
            {
                result.Data = 0;
                return result;
            }

            result.Data = await _queryRepository.Table<InstagramConversation>()
                .Where(x => x.ConnectionId == connection.Id)
                .SumAsync(x => (int?)x.UnreadCount) ?? 0;
            return result;
        }

        public async Task<Result<InstagramMessageModel>> ReplyAsync(int adminUserId, InstagramReplyModel model)
        {
            var result = new Result<InstagramMessageModel>();
            if (model.ConversationId <= 0 || string.IsNullOrWhiteSpace(model.Text))
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Conversation and text are required.";
                return result;
            }

            var text = model.Text.Trim();
            if (text.Length > 1000)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = "Message exceeds Instagram text limit.";
                return result;
            }

            var conversation = await _queryRepository.Table<InstagramConversation>()
                .Include(x => x.Connection)
                .FirstOrDefaultAsync(x => x.Id == model.ConversationId);

            if (conversation?.Connection == null || !conversation.Connection.IsActive)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = "Conversation not found or Instagram is disconnected.";
                return result;
            }

            var accessToken = ResolveAccessToken(conversation.Connection);
            var sendResult = await _graphClient.SendTextMessageAsync(
                conversation.Connection.InstagramUserId,
                accessToken,
                conversation.ParticipantIgSid,
                text,
                model.UseHumanAgentTag);

            if (!sendResult.Succeeded)
            {
                result.Status = ResultStatusEnum.Failed;
                result.Message = sendResult.ErrorMessage ?? "Failed to send Instagram message.";
                return result;
            }

            var now = DateTime.UtcNow;
            var message = new InstagramMessage
            {
                ConversationId = conversation.Id,
                ExternalMessageId = sendResult.MessageId,
                Direction = InstagramMessageDirection.Outbound,
                Text = text,
                SentAtUtc = now,
                IsRead = true,
                IsHumanAgent = model.UseHumanAgentTag,
                SentByAdminUserId = adminUserId,
                CreatedAtUtc = now
            };

            await _commandRepository.InsertAsync(message);

            conversation.LastMessagePreview = Truncate(text, 200);
            conversation.LastMessageAtUtc = now;
            conversation.LastMessageFromCustomer = false;
            conversation.UpdatedAtUtc = now;

            await _commandRepository.SaveChangesAsync();

            result.Data = MapMessage(message);
            return result;
        }

        public string? VerifyWebhookChallenge(string mode, string verifyToken, string challenge)
        {
            if (mode == "subscribe" &&
                !string.IsNullOrWhiteSpace(_options.WebhookVerifyToken) &&
                verifyToken == _options.WebhookVerifyToken)
            {
                return challenge;
            }

            return null;
        }

        public bool VerifyWebhookSignature(string rawBody, string? signatureHeader)
        {
            if (string.IsNullOrWhiteSpace(_options.AppSecret))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(signatureHeader) ||
                !signatureHeader.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var provided = signatureHeader["sha256=".Length..];
            var key = Encoding.UTF8.GetBytes(_options.AppSecret);
            var hash = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(rawBody));
            var expected = Convert.ToHexString(hash).ToLowerInvariant();
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected),
                Encoding.UTF8.GetBytes(provided.ToLowerInvariant()));
        }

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
                    _logger.LogWarning("Webhook for unknown Instagram account {IgId}", igAccountId);
                    continue;
                }

                if (entry.TryGetProperty("messaging", out var messaging) &&
                    messaging.ValueKind == JsonValueKind.Array)
                {
                    foreach (var eventEl in messaging.EnumerateArray())
                    {
                        await ProcessMessagingEventAsync(connection, eventEl);
                    }
                }
            }

            await _commandRepository.SaveChangesAsync();
        }

        private async Task ProcessMessagingEventAsync(InstagramConnection connection, JsonElement eventEl)
        {
            if (!eventEl.TryGetProperty("message", out var messageEl))
            {
                return;
            }

            // Ignore echo of outbound messages we already stored
            if (messageEl.TryGetProperty("is_echo", out var echoEl) && echoEl.GetBoolean())
            {
                return;
            }

            var senderId = eventEl.TryGetProperty("sender", out var sender) && sender.TryGetProperty("id", out var sid)
                ? sid.GetString()
                : null;
            var recipientId = eventEl.TryGetProperty("recipient", out var recipient) && recipient.TryGetProperty("id", out var rid)
                ? rid.GetString()
                : null;

            if (string.IsNullOrWhiteSpace(senderId))
            {
                return;
            }

            // Inbound: sender is customer, recipient is our IG account
            var isInbound = !string.Equals(senderId, connection.InstagramUserId, StringComparison.Ordinal);
            var participantId = isInbound ? senderId : recipientId;
            if (string.IsNullOrWhiteSpace(participantId) ||
                string.Equals(participantId, connection.InstagramUserId, StringComparison.Ordinal))
            {
                return;
            }

            var mid = messageEl.TryGetProperty("mid", out var midEl) ? midEl.GetString() : null;
            if (!string.IsNullOrWhiteSpace(mid))
            {
                var exists = await _queryRepository.Table<InstagramMessage>()
                    .AnyAsync(x => x.ExternalMessageId == mid);
                if (exists)
                {
                    return;
                }
            }

            var conversation = await _queryRepository.Table<InstagramConversation>()
                .FirstOrDefaultAsync(x => x.ConnectionId == connection.Id && x.ParticipantIgSid == participantId);

            var now = DateTime.UtcNow;
            if (conversation == null)
            {
                conversation = new InstagramConversation
                {
                    ConnectionId = connection.Id,
                    ParticipantIgSid = participantId,
                    CreatedAtUtc = now,
                    UpdatedAtUtc = now
                };
                await _commandRepository.InsertAsync(conversation);

                try
                {
                    var token = ResolveAccessToken(connection);
                    var profile = await _graphClient.GetParticipantProfileAsync(
                        connection.InstagramUserId, participantId, token);
                    if (profile != null)
                    {
                        conversation.ParticipantUsername = profile.Username;
                        conversation.ParticipantName = profile.Name;
                        conversation.ParticipantProfilePictureUrl = profile.ProfilePictureUrl;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Could not load participant profile for {Participant}", participantId);
                }
            }

            var text = messageEl.TryGetProperty("text", out var textEl) ? textEl.GetString() : null;
            string? attachmentType = null;
            string? attachmentUrl = null;
            if (messageEl.TryGetProperty("attachments", out var attachments) &&
                attachments.ValueKind == JsonValueKind.Array)
            {
                var first = attachments.EnumerateArray().FirstOrDefault();
                if (first.ValueKind != JsonValueKind.Undefined)
                {
                    attachmentType = first.TryGetProperty("type", out var typeEl) ? typeEl.GetString() : null;
                    if (first.TryGetProperty("payload", out var payload) &&
                        payload.TryGetProperty("url", out var urlEl))
                    {
                        attachmentUrl = urlEl.GetString();
                    }
                }
            }

            long timestampMs = 0;
            if (eventEl.TryGetProperty("timestamp", out var tsEl))
            {
                timestampMs = tsEl.ValueKind == JsonValueKind.Number ? tsEl.GetInt64() : 0;
            }

            var sentAt = timestampMs > 0
                ? DateTimeOffset.FromUnixTimeMilliseconds(timestampMs).UtcDateTime
                : now;

            var entity = new InstagramMessage
            {
                Conversation = conversation,
                ExternalMessageId = mid,
                Direction = isInbound ? InstagramMessageDirection.Inbound : InstagramMessageDirection.Outbound,
                Text = text,
                AttachmentType = attachmentType,
                AttachmentUrl = attachmentUrl,
                SentAtUtc = sentAt,
                IsRead = !isInbound,
                CreatedAtUtc = now
            };

            await _commandRepository.InsertAsync(entity);

            var preview = !string.IsNullOrWhiteSpace(text)
                ? text
                : attachmentType != null ? $"[{attachmentType}]" : "[message]";

            conversation.LastMessagePreview = Truncate(preview!, 200);
            conversation.LastMessageAtUtc = sentAt;
            conversation.LastMessageFromCustomer = isInbound;
            conversation.UpdatedAtUtc = now;
            if (isInbound)
            {
                conversation.UnreadCount += 1;
            }
        }

        private async Task<InstagramConnection?> GetActiveConnectionAsync() =>
            await _queryRepository.Table<InstagramConnection>()
                .AsNoTracking()
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.ConnectedAtUtc)
                .FirstOrDefaultAsync();

        private string ResolveAccessToken(InstagramConnection connection)
        {
            if (!string.IsNullOrWhiteSpace(connection.EncryptedPageAccessToken))
            {
                return _tokenProtector.Unprotect(connection.EncryptedPageAccessToken);
            }

            return _tokenProtector.Unprotect(connection.EncryptedAccessToken);
        }

        private static InstagramConversationModel MapConversation(InstagramConversation x) => new()
        {
            Id = x.Id,
            ParticipantIgSid = x.ParticipantIgSid,
            ParticipantUsername = x.ParticipantUsername,
            ParticipantName = x.ParticipantName,
            ParticipantProfilePictureUrl = x.ParticipantProfilePictureUrl,
            LastMessagePreview = x.LastMessagePreview,
            LastMessageAtUtc = x.LastMessageAtUtc,
            LastMessageFromCustomer = x.LastMessageFromCustomer,
            UnreadCount = x.UnreadCount
        };

        private static InstagramMessageModel MapMessage(InstagramMessage m) => new()
        {
            Id = m.Id,
            ExternalMessageId = m.ExternalMessageId,
            Direction = m.Direction == InstagramMessageDirection.Inbound ? "inbound" : "outbound",
            Text = m.Text,
            AttachmentType = m.AttachmentType,
            AttachmentUrl = m.AttachmentUrl,
            SentAtUtc = m.SentAtUtc,
            IsRead = m.IsRead,
            IsHumanAgent = m.IsHumanAgent,
            SentByAdminUserId = m.SentByAdminUserId
        };

        private static string Truncate(string value, int max) =>
            value.Length <= max ? value : value[..(max - 1)] + "…";
    }
}
