using Hydra.Crm.Core.Models.Message;
using Hydra.Kernel.GeneralModels;


namespace Hydra.Crm.Core.Interfaces
{
    public interface IMessageService
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        Task<Result<PaginatedList<MessageModel>>> GetAllMessages(GridDataBound dataGrid);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <param name="toUserId"></param>
        /// <returns></returns>
        Task<Result<PaginatedList<MessageModel>>> GetInbox(GridDataBound dataGrid, int toUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        Task<Result<PaginatedList<MessageModel>>> GetPublicInbox(GridDataBound dataGrid);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <param name="toUserId"></param>
        /// <returns></returns>
        Task<Result<PaginatedList<MessageModel>>> GetDeletedInbox(GridDataBound dataGrid, int toUserId);


        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <param name="fromUserId"></param>
        /// <returns></returns>
        Task<Result<PaginatedList<MessageModel>>> GetSent(GridDataBound dataGrid, int fromUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <param name="fromUserId"></param>
        /// <returns></returns>
        Task<Result<PaginatedList<MessageModel>>> GetDrafts(GridDataBound dataGrid, int fromUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <param name="fromUserId"></param>
        /// <returns></returns>
        Task<Result<PaginatedList<MessageModel>>> GetDeletedSent(GridDataBound dataGrid, int fromUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <returns></returns>
        Task<Result<MessageModel>> GetByIdForPublic(int messageId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUserId"></param>
        /// <returns></returns>
        Task<Result<MessageModel>> GetByIdForSender(int messageId, int fromUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUserId"></param>
        /// <returns></returns>
        Task<Result<MessageModel>> GetByIdForReceiver(int messageId, int toUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        Task<Result<MessageModel>> Send(MessageModel messageModel, int currentUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageModel"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        Task<Result<MessageModel>> SaveDraft(MessageModel messageModel, int currentUserId);
        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageModel"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        Task<Result<MessageModel>> Add(MessageModel messageModel);
        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageModel"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        Task<Result<MessageModel>> Update(MessageModel messageModel, int currentUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        Task<Result> DeleteDraft(int messageId, int currentUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        Task<Result> Delete(int messageId, int currentUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUserId"></param>
        /// <returns></returns>
        Task<Result> Restore(int messageId, int currentUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        Task<Result> Pin(int messageId, int currentUserId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        Task<Result> Read(int messageId, int currentUserId);

        /// <summary>
        /// Unread inbox messages for the current user.
        /// </summary>
        Task<Result<int>> GetUnreadCount(int toUserId);

        /// <summary>
        /// Support conversations for staff, grouped by customer.
        /// </summary>
        Task<Result<List<ConversationModel>>> GetConversations(int staffUserId);

        /// <summary>
        /// Timeline of messages between staff and one customer.
        /// </summary>
        Task<Result<ConversationDetailModel>> GetConversationDetail(int staffUserId, int customerUserId);

        /// <summary>
        /// Mark all unread inbox messages from a customer as read for the staff user.
        /// </summary>
        Task<Result> ReadConversation(int staffUserId, int customerUserId);

        /// <summary>
        /// Attachment file info for a message the current user can access (sender or recipient).
        /// </summary>
        Task<Result<List<MessageAttachmentFileModel>>> GetMyMessageAttachments(int userId, int messageId);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <returns></returns>
        Task<Result> RemoveDraft(int messageId, int currentUserId);

    }
}
