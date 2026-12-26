using Hydra.Crm.Core.Interfaces;
using Hydra.Crm.Core.Models.Message;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Hydra.Auth.Interface;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel;
using Hydra.Kernel.Constants;
using MiniValidation;

namespace Hydra.Crm.Api.Handler
{
    public static class MessageHandler
    {
        private static Result InvalidLength(string propertyName)
        {
            var result = new Result
            {
                Status = ResultStatusEnum.InvalidValidation,
                Message = "Input exceeds the maximum allowed length."
            };
            result.Errors.Add(new Error(propertyName, "Input exceeds the maximum allowed length."));
            return result;
        }

        private static Result? ValidateVisitorContactFields(MessageModel messageModel)
        {
            // Validate before name/family merge and knowing prepend
            if (HydraHelper.ExceedsMaxLength(messageModel.Name, InputLengthLimits.ContactName))
                return InvalidLength(nameof(messageModel.Name));
            if (HydraHelper.ExceedsMaxLength(messageModel.Family, InputLengthLimits.ContactFamily))
                return InvalidLength(nameof(messageModel.Family));
            if (HydraHelper.ExceedsMaxLength(messageModel.Email, InputLengthLimits.MessageEmail))
                return InvalidLength(nameof(messageModel.Email));
            if (HydraHelper.ExceedsMaxLength(messageModel.Subject, InputLengthLimits.MessageSubject))
                return InvalidLength(nameof(messageModel.Subject));
            if (HydraHelper.ExceedsMaxLength(messageModel.Content, InputLengthLimits.MessageContent))
                return InvalidLength(nameof(messageModel.Content));
            if (HydraHelper.ExceedsMaxLength(messageModel.Knowing, InputLengthLimits.MessageKnowing))
                return InvalidLength(nameof(messageModel.Knowing));

            if (!MiniValidator.TryValidate(messageModel, out _))
            {
                var result = new Result
                {
                    Status = ResultStatusEnum.InvalidValidation,
                    Message = "Invalid message payload."
                };
                return result;
            }

            return null;
        }

        private static void MergeVisitorIdentityAndKnowing(MessageModel messageModel)
        {
            var combinedName = $"{messageModel.Name?.Trim()} {messageModel.Family?.Trim()}".Trim();
            if (combinedName.Length > InputLengthLimits.MessageName)
                combinedName = combinedName[..InputLengthLimits.MessageName];
            messageModel.Name = combinedName;

            if (!string.IsNullOrWhiteSpace(messageModel.Knowing))
            {
                messageModel.Content = "[" + messageModel.Knowing + "]<br>" + messageModel.Content;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> GetAllMessages(IMessageService _messageService, GridDataBound dataGrid)
        {
            var result = await _messageService.GetAllMessages(dataGrid);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> GetInboxMessages(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, GridDataBound dataGrid)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.GetInbox(dataGrid, userId);

            return Results.Ok(result);

        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> GetPublicInboxMessages(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, GridDataBound dataGrid)
        {
            var result = await _messageService.GetPublicInbox(dataGrid);

            return Results.Ok(result);

        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> GetDeletedInboxMessages(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, GridDataBound dataGrid)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.GetDeletedInbox(dataGrid, userId);

            return Results.Ok(result);

        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> GetSentMessages(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, GridDataBound dataGrid)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.GetSent(dataGrid, userId);

            return Results.Ok(result);

        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> GetDraftMessages(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, GridDataBound dataGrid)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.GetDrafts(dataGrid, userId);

            return Results.Ok(result);

        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> GetDeletedSentMessages(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, GridDataBound dataGrid)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.GetDeletedSent(dataGrid, userId);

            return Results.Ok(result);

        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> GetMessageByIdForPublic(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, int messageId)
        {
            var result = await _messageService.GetByIdForPublic(messageId);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> GetMessageByIdForReceiver(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, int messageId)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.GetByIdForReceiver(messageId, userId);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> GetMessageByIdForSender(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, int messageId)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.GetByIdForSender(messageId, userId);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> SendPublicMessage(
            ClaimsPrincipal userClaim,
            IMessageService _messageService,
            [FromBody] MessageModel messageModel
            )
        {
            var userId = userClaim.GetUserId();

            messageModel.FromUserId = userId;

            messageModel.MessageType = Core.Domain.Message.MessageType.Public;

            var result = await _messageService.Send(messageModel, userId);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> SendPrivateMessage(
            ClaimsPrincipal userClaim,
            IMessageService _messageService,
            [FromBody] MessageModel messageModel
            )
        {
            var userId = userClaim.GetUserId();

            messageModel.FromUserId = userId;

            messageModel.MessageType = Core.Domain.Message.MessageType.Private;

            var result = await _messageService.Send(messageModel, userId);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> SendRequestMessage(
            IMessageService _messageService, IMessageSettingsService _messageSettingsService, IUserService _user,
            [FromBody] MessageModel messageModel
            )
        {
            var validation = ValidateVisitorContactFields(messageModel);
            if (validation is not null)
                return Results.Ok(validation);

            messageModel.FromUserId = null;
            MergeVisitorIdentityAndKnowing(messageModel);

            messageModel.MessageType = Core.Domain.Message.MessageType.Request;

            var settings = _messageSettingsService.GetSettings().Data;

            messageModel.ToUserIds = settings.RecipientIdsForRequestMessage.ToList();

            if (!messageModel.ToUserIds.Any())
            {
                var adminuser = (await _user.GetAdminUser()).Data;
                messageModel.ToUserIds.Add(adminuser.Id);
            }

            var result = await _messageService.Send(messageModel, 0);

            return Results.Ok(result);
        }

        /// <summary>
        /// Authenticated storefront user support request (ticket-like), linked to FromUserId.
        /// </summary>
        public static async Task<IResult> SendMyRequestMessage(
            ClaimsPrincipal userClaim,
            IMessageService _messageService,
            IMessageSettingsService _messageSettingsService,
            IUserService _user,
            [FromBody] UserRequestMessageModel requestModel)
        {
            if (!MiniValidator.TryValidate(requestModel, out _))
                return Results.Ok(InvalidLength(nameof(requestModel.Content)));

            var userId = userClaim.GetUserId();
            var name = userClaim.GetName() ?? string.Empty;
            if (name.Length > InputLengthLimits.MessageName)
                name = name[..InputLengthLimits.MessageName];
            var email = userClaim.GetEmail() ?? string.Empty;
            if (email.Length > InputLengthLimits.MessageEmail)
                email = email[..InputLengthLimits.MessageEmail];

            var content = requestModel.Content;
            if (!string.IsNullOrWhiteSpace(requestModel.Knowing))
            {
                content = "[" + requestModel.Knowing + "]<br>" + content;
            }

            var messageModel = new MessageModel
            {
                FromUserId = userId,
                Name = name,
                Family = string.Empty,
                Email = email,
                Subject = requestModel.Subject,
                Content = content,
                MessageType = Core.Domain.Message.MessageType.Request,
                Attachments = new List<int>(),
                ToUserIds = new List<int>(),
            };

            var settings = _messageSettingsService.GetSettings().Data;
            messageModel.ToUserIds = settings.RecipientIdsForRequestMessage.ToList();

            if (!messageModel.ToUserIds.Any())
            {
                var adminuser = (await _user.GetAdminUser()).Data;
                messageModel.ToUserIds.Add(adminuser.Id);
            }

            var result = await _messageService.Send(messageModel, userId);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> SendContactMessage(
            IMessageService _messageService, IMessageSettingsService _messageSettingsService, IUserService _user,
            [FromBody] MessageModel messageModel
            )
        {
            var validation = ValidateVisitorContactFields(messageModel);
            if (validation is not null)
                return Results.Ok(validation);

            messageModel.FromUserId = null;
            MergeVisitorIdentityAndKnowing(messageModel);

            messageModel.MessageType = Core.Domain.Message.MessageType.Contact;

            var settings = _messageSettingsService.GetSettings().Data;

            messageModel.ToUserIds = settings.RecipientIdsForContactMessage.ToList();

            if (!messageModel.ToUserIds.Any())
            {
                var adminuser = (await _user.GetAdminUser()).Data;
                messageModel.ToUserIds.Add(adminuser.Id);
            }

            var result = await _messageService.Send(messageModel, 0);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> SaveDraftMessage(
            ClaimsPrincipal userClaim,
            IMessageService _messageService,
            [FromBody] MessageModel messageModel
            )
        {
            var userId = userClaim.GetUserId();

            messageModel.FromUserId = userId;

            var result = await _messageService.SaveDraft(messageModel, userId);

            return Results.Ok(result);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> DeleteDraftMessage(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, int messageId)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.DeleteDraft(messageId, userId);

            return Results.Ok(result);

        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> DeleteMessage(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, int messageId)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.Delete(messageId, userId);

            return Results.Ok(result);

        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> RestoreMessage(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, int messageId)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.Restore(messageId, userId);

            return Results.Ok(result);

        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> PinMessage(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, int messageId)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.Pin(messageId, userId);

            return Results.Ok(result);

        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> ReadMessage(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, int messageId)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.Read(messageId, userId);

            return Results.Ok(result);

        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="_messageService"></param>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public static async Task<IResult> RemoveDraftMessage(
            ClaimsPrincipal userClaim,
             IMessageService _messageService, int messageId)
        {
            var userId = userClaim.GetUserId();

            var result = await _messageService.RemoveDraft(messageId, userId);

            return Results.Ok(result);

        }

        /// <summary>
        /// Unread message count for the current user inbox.
        /// </summary>
        public static async Task<IResult> GetUnreadMessageCount(
            ClaimsPrincipal userClaim,
            IMessageService _messageService)
        {
            var userId = userClaim.GetUserId();
            var result = await _messageService.GetUnreadCount(userId);
            return Results.Ok(result);
        }

        /// <summary>
        /// Admin support conversations grouped by customer.
        /// </summary>
        public static async Task<IResult> GetConversations(
            ClaimsPrincipal userClaim,
            IMessageService _messageService)
        {
            var userId = userClaim.GetUserId();
            var result = await _messageService.GetConversations(userId);
            return Results.Ok(result);
        }

        /// <summary>
        /// Admin↔customer conversation timeline.
        /// </summary>
        public static async Task<IResult> GetConversationDetail(
            ClaimsPrincipal userClaim,
            IMessageService _messageService,
            int userId)
        {
            var staffId = userClaim.GetUserId();
            var result = await _messageService.GetConversationDetail(staffId, userId);
            return Results.Ok(result);
        }

        /// <summary>
        /// Mark all unread messages from a customer as read for the current staff user.
        /// </summary>
        public static async Task<IResult> ReadConversation(
            ClaimsPrincipal userClaim,
            IMessageService _messageService,
            int userId)
        {
            var staffId = userClaim.GetUserId();
            var result = await _messageService.ReadConversation(staffId, userId);
            return Results.Ok(result);
        }

        /// <summary>
        /// Attachment files for a message the current user can access (storefront).
        /// </summary>
        public static async Task<IResult> GetMyMessageAttachments(
            ClaimsPrincipal userClaim,
            IMessageService _messageService,
            int messageId)
        {
            var userId = userClaim.GetUserId();
            var result = await _messageService.GetMyMessageAttachments(userId, messageId);
            return Results.Ok(result);
        }
    }
}