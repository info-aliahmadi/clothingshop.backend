using System.Net;
using System.Text.RegularExpressions;
using Hydra.Crm.Core.Domain.Message;
using Hydra.Crm.Core.Interfaces;
using Hydra.Crm.Core.Models.Message;
using Hydra.FileStorage.Core.Domain;
using Hydra.Kernel.Extension;
using Hydra.Kernel.Interface;
using Hydra.Kernel.GeneralModels;
using Microsoft.EntityFrameworkCore;


using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Crm.Api.Services
{
    public class MessageService : IMessageService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IMessageNotificationService _messageNotificationService;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;


        public MessageService(IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IMessageNotificationService messageNotificationService,
            IStringLocalizer<SharedResource> sharedlocalizer)
        {
            _sharedlocalizer = sharedlocalizer;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _messageNotificationService = messageNotificationService;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<MessageModel>>> GetAllMessages(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<MessageModel>>();
            try
            {
                var list = await (from message in _queryRepository.Table<Message>().Include(x => x.FromUser).Include(x => x.MessageUsers).ThenInclude(x => x.ToUser)
                                  select new MessageModel()
                                  {
                                      Id = message.Id,
                                      MessageType = message.MessageType,
                                      Name = message.Name,
                                      Email = message.Email,
                                      Subject = message.Subject,
                                      Content = message.Content,
                                      RegisterDate = message.RegisterDate,
                                      IsDraft = message.IsDraft,
                                      IsDeleted = message.IsDeleted,
                                      FromUserId = message.FromUserId,
                                      HaveAttachment = message.MessageAttachments.Any(),
                                      FromUser = new AuthorModel()
                                      {
                                          Id = message.FromUser.Id,
                                          Name = message.FromUser.Name,
                                          UserName = message.FromUser.UserName,
                                          Avatar = message.FromUser.Avatar
                                      },
                                      ToUsers = message.MessageUsers.Select(x => new MessageUserModel()
                                      {
                                          ToUserId = x.ToUserId,
                                          IsRead = x.IsRead,
                                          IsDeleted = x.IsDeleted,
                                          IsPin = x.IsPin,
                                          ToUser = new AuthorModel()
                                          {
                                              Id = x.ToUser.Id,
                                              Name = x.ToUser.Name,
                                              UserName = x.ToUser.UserName,
                                              Avatar = x.ToUser.Avatar
                                          }
                                      }).ToList(),
                                      //Attachments = message.MessageAttachments.Select(x => x.AttachmentId).ToList()

                                  }).OrderByDescending(x => x.RegisterDate).ToPaginatedListAsync(dataGrid);


                result.Data = list;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <param name="toUserId"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<MessageModel>>> GetInbox(GridDataBound dataGrid, int toUserId)
        {
            var result = new Result<PaginatedList<MessageModel>>();

            try
            {
                var list = await (from user in _queryRepository.Table<MessageUser>().Include(x => x.ToUser)
                                  join message in _queryRepository.Table<Message>().Include(x => x.FromUser) on user.MessageId equals message.Id into messages
                                  from userMessage in messages.DefaultIfEmpty()
                                  where user.ToUserId == toUserId && user.IsDeleted == false && userMessage.IsDraft == false && userMessage.IsDeleted == false && userMessage.MessageType != MessageType.Public
                                  select new MessageModel()
                                  {
                                      Id = userMessage.Id,
                                      MessageType = userMessage.MessageType,
                                      Name = userMessage.Name,
                                      Email = userMessage.Email,
                                      Subject = userMessage.Subject,
                                      Content = userMessage.Content,
                                      RegisterDate = userMessage.RegisterDate,
                                      IsDraft = userMessage.IsDraft,
                                      FromUserId = userMessage.FromUserId,
                                      HaveAttachment = userMessage.MessageAttachments.Any(),
                                      Attachments = userMessage.MessageAttachments.Select(x => x.AttachmentId).ToList(),
                                      FromUser = new AuthorModel()
                                      {
                                          Id = userMessage!.FromUser!.Id,
                                          Name = userMessage!.FromUser!.Name,
                                          UserName = userMessage!.FromUser!.UserName,
                                          Avatar = userMessage!.FromUser!.Avatar
                                      },
                                      ToUser = new MessageUserModel()
                                      {
                                          ToUserId = user.ToUserId,
                                          IsDeleted = user.IsDeleted,
                                          IsRead = user.IsRead,
                                          IsPin = user.IsPin
                                      }

                                  }).OrderByDescending(x => x.ToUser.IsPin).ThenByDescending(x => x.RegisterDate).ToPaginatedListAsync(dataGrid);


                result.Data = list;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<MessageModel>>> GetPublicInbox(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<MessageModel>>();
            try
            {

                var list = await (from message in _queryRepository.Table<Message>().Include(x => x.FromUser).Include(x => x.MessageAttachments)
                                  where message.IsDeleted == false && message.IsDraft == false && message.MessageType == MessageType.Public
                                  select new MessageModel()
                                  {
                                      Id = message.Id,
                                      MessageType = message.MessageType,
                                      Name = message.Name,
                                      Email = message.Email,
                                      Subject = message.Subject,
                                      Content = message.Content,
                                      RegisterDate = message.RegisterDate,
                                      IsDraft = message.IsDraft,
                                      IsDeleted = message.IsDeleted,
                                      FromUserId = message.FromUserId,
                                      HaveAttachment = message.MessageAttachments.Any(),
                                      FromUser = new AuthorModel()
                                      {
                                          Id = message!.FromUser!.Id,
                                          Name = message!.FromUser!.Name,
                                          UserName = message!.FromUser!.UserName,
                                          Avatar = message!.FromUser!.Avatar
                                      },

                                  }).OrderByDescending(x => x.RegisterDate).ToPaginatedListAsync(dataGrid);


                result.Data = list;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <param name="toUserId"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<MessageModel>>> GetDeletedInbox(GridDataBound dataGrid, int toUserId)
        {
            var result = new Result<PaginatedList<MessageModel>>();
            try
            {

                var list = await (from user in _queryRepository.Table<MessageUser>().Include(x => x.ToUser)
                                  join message in _queryRepository.Table<Message>().Include(x => x.FromUser) on user.MessageId equals message.Id into messages
                                  from userMessage in messages.DefaultIfEmpty()
                                  where user.ToUserId == toUserId && user.IsDeleted == true && userMessage.IsDraft == false && userMessage.MessageType != MessageType.Public
                                  select new MessageModel()
                                  {
                                      Id = userMessage.Id,
                                      MessageType = userMessage.MessageType,
                                      Name = userMessage.Name,
                                      Email = userMessage.Email,
                                      Subject = userMessage.Subject,
                                      Content = userMessage.Content,
                                      RegisterDate = userMessage.RegisterDate,
                                      IsDraft = userMessage.IsDraft,
                                      IsDeleted = userMessage.IsDeleted,
                                      FromUserId = userMessage.FromUserId,
                                      HaveAttachment = userMessage.MessageAttachments.Any(),
                                      FromUser = new AuthorModel()
                                      {
                                          Id = userMessage!.FromUser!.Id,
                                          Name = userMessage!.FromUser!.Name,
                                          UserName = userMessage!.FromUser!.UserName,
                                          Avatar = userMessage!.FromUser!.Avatar
                                      },
                                      ToUser = new MessageUserModel()
                                      {
                                          ToUserId = user.ToUserId,
                                          IsDeleted = user.IsDeleted,
                                          IsRead = user.IsRead,
                                          IsPin = user.IsPin
                                      }

                                  }).OrderByDescending(x => x.ToUser.IsPin).ThenByDescending(x => x.RegisterDate).ToPaginatedListAsync(dataGrid);


                result.Data = list;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <param name="fromUserId"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<MessageModel>>> GetSent(GridDataBound dataGrid, int fromUserId)
        {
            var result = new Result<PaginatedList<MessageModel>>();
            try
            {

                var list = await (from message in _queryRepository.Table<Message>().Include(x => x.MessageUsers).ThenInclude(x => x.ToUser)
                                  where message.FromUserId == fromUserId && message.IsDeleted == false && message.IsDraft == false
                                  select new MessageModel()
                                  {
                                      Id = message.Id,
                                      MessageType = message.MessageType,
                                      Subject = message.Subject,
                                      Content = message.Content,
                                      RegisterDate = message.RegisterDate,
                                      IsDraft = message.IsDraft,
                                      IsDeleted = message.IsDeleted,
                                      FromUserId = message.FromUserId,
                                      HaveAttachment = message.MessageAttachments.Any(),
                                      Attachments = message.MessageAttachments.Select(x => x.AttachmentId).ToList(),
                                      ToUsers = message.MessageUsers!.Select(x => new MessageUserModel()
                                      {
                                          ToUserId = x.ToUserId,
                                          IsRead = x.IsRead,
                                          ToUser = new AuthorModel()
                                          {
                                              Id = x.ToUser.Id,
                                              Name = x.ToUser.Name,
                                              UserName = x!.ToUser!.UserName,
                                              Avatar = x.ToUser.Avatar
                                          }
                                      }).ToList(),

                                  }).OrderByDescending(x => x.RegisterDate).ToPaginatedListAsync(dataGrid);


                result.Data = list;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <param name="fromUserId"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<MessageModel>>> GetDrafts(GridDataBound dataGrid, int fromUserId)
        {
            var result = new Result<PaginatedList<MessageModel>>();
            try
            {

                var list = await (from message in _queryRepository.Table<Message>().Include(x => x.MessageUsers).ThenInclude(x => x.ToUser)
                                  where message.FromUserId == fromUserId && message.IsDeleted == false && message.IsDraft == true
                                  select new MessageModel()
                                  {
                                      Id = message.Id,
                                      MessageType = message.MessageType,
                                      Subject = message.Subject,
                                      Content = message.Content,
                                      RegisterDate = message.RegisterDate,
                                      IsDraft = message.IsDraft,
                                      IsDeleted = message.IsDeleted,
                                      FromUserId = message.FromUserId,
                                      HaveAttachment = message.MessageAttachments.Any(),
                                      ToUsers = message.MessageUsers!.Select(x => new MessageUserModel()
                                      {
                                          ToUserId = x.ToUserId,
                                          IsRead = x.IsRead,
                                          ToUser = new AuthorModel()
                                          {
                                              Id = x.ToUser.Id,
                                              Name = x.ToUser.Name,
                                              UserName = x!.ToUser!.UserName,
                                              Avatar = x.ToUser.Avatar
                                          }
                                      }).ToList(),

                                  }).OrderByDescending(x => x.RegisterDate).ToPaginatedListAsync(dataGrid);


                result.Data = list;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <param name="fromUserId"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<MessageModel>>> GetDeletedSent(GridDataBound dataGrid, int fromUserId)
        {
            var result = new Result<PaginatedList<MessageModel>>();
            try
            {

                var list = await (from message in _queryRepository.Table<Message>().Include(x => x.MessageUsers).ThenInclude(x => x.ToUser)
                                  where message.FromUserId == fromUserId && message.IsDeleted == true
                                  select new MessageModel()
                                  {
                                      Id = message.Id,
                                      MessageType = message.MessageType,
                                      Subject = message.Subject,
                                      Content = message.Content,
                                      RegisterDate = message.RegisterDate,
                                      IsDraft = message.IsDraft,
                                      IsDeleted = message.IsDeleted,
                                      FromUserId = message.FromUserId
                                  }).OrderByDescending(x => x.RegisterDate).ToPaginatedListAsync(dataGrid);


                result.Data = list;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<MessageModel>> GetByIdForPublic(int messageId)
        {
            var result = new Result<MessageModel>();
            try
            {
                var messageModel = (from message in _queryRepository.Table<Message>().Include(x => x.FromUser).Include(x => x.MessageAttachments)
                                    where message.MessageType == MessageType.Public && message.Id == messageId
                                    select new MessageModel()
                                    {
                                        Id = message.Id,
                                        MessageType = message.MessageType,
                                        Name = message.Name,
                                        Subject = message.Subject,
                                        Content = message.Content,
                                        RegisterDate = message.RegisterDate,
                                        IsDraft = message.IsDraft,
                                        IsDeleted = message.IsDeleted,
                                        FromUserId = message.FromUserId,
                                        Attachments = message.MessageAttachments.Select(x => x.AttachmentId).ToList(),
                                        FromUser = new AuthorModel()
                                        {
                                            Id = message!.FromUser!.Id,
                                            Name = message!.FromUser!.Name,
                                            UserName = message!.FromUser!.UserName,
                                            Avatar = message!.FromUser!.Avatar
                                        }

                                    }).FirstOrDefault();

                result.Data = messageModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<MessageModel>> GetByIdForSender(int messageId, int fromUserId)
        {
            var result = new Result<MessageModel>();
            try
            {
                var messageModel = await (from userMessage in _queryRepository.Table<Message>().Include(x => x.FromUser).Include(x => x.MessageUsers).Include(x => x.MessageAttachments)
                                          where userMessage.FromUserId == fromUserId && userMessage.Id == messageId
                                          select new MessageModel()
                                          {
                                              Id = userMessage.Id,
                                              MessageType = userMessage.MessageType,
                                              Name = userMessage.Name,
                                              Email = userMessage.Email,
                                              Subject = userMessage.Subject,
                                              Content = userMessage.Content,
                                              RegisterDate = userMessage.RegisterDate,
                                              IsDraft = userMessage.IsDraft,
                                              IsDeleted = userMessage.IsDeleted,
                                              FromUserId = userMessage.FromUserId,
                                              Attachments = userMessage.MessageAttachments.Select(x => x.AttachmentId).ToList(),
                                              FromUser = new AuthorModel()
                                              {
                                                  Id = userMessage!.FromUser!.Id,
                                                  Name = userMessage!.FromUser!.Name,
                                                  UserName = userMessage!.FromUser!.UserName,
                                                  Avatar = userMessage!.FromUser!.Avatar
                                              },
                                              ToUserIds = userMessage.MessageUsers.Select(x => x.ToUserId).ToList(),
                                              ToUsers = userMessage.MessageUsers!.Select(x => new MessageUserModel()
                                              {
                                                  ToUserId = x.ToUserId,
                                                  IsRead = x.IsRead,
                                                  ToUser = new AuthorModel()
                                                  {
                                                      Id = x.ToUser.Id,
                                                      Name = x.ToUser.Name,
                                                      UserName = x!.ToUser!.UserName,
                                                      Avatar = x.ToUser.Avatar
                                                  }
                                              }).ToList()

                                          }).FirstOrDefaultAsync();

                result.Data = messageModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<MessageModel>> GetByIdForReceiver(int messageId, int toUserId)
        {
            var result = new Result<MessageModel>();
            try
            {
                var messageModel = await (from user in _queryRepository.Table<MessageUser>().Include(x => x.ToUser)
                                          join msg in _queryRepository.Table<Message>().Include(x => x.FromUser).Include(x => x.MessageAttachments) on user.MessageId equals msg.Id into messages
                                          from userMessage in messages.DefaultIfEmpty()
                                          where user.ToUserId == toUserId && userMessage.IsDraft == false && userMessage.Id == messageId
                                          select new MessageModel()
                                          {
                                              Id = userMessage.Id,
                                              MessageType = userMessage.MessageType,
                                              Name = userMessage.Name,
                                              Email = userMessage.Email,
                                              Subject = userMessage.Subject,
                                              Content = userMessage.Content,
                                              RegisterDate = userMessage.RegisterDate,
                                              IsDraft = userMessage.IsDraft,
                                              IsDeleted = userMessage.IsDeleted,
                                              FromUserId = userMessage.FromUserId,
                                              Attachments = userMessage.MessageAttachments.Select(x => x.AttachmentId).ToList(),
                                              FromUser = new AuthorModel()
                                              {
                                                  Id = userMessage!.FromUser!.Id,
                                                  Name = userMessage!.FromUser!.Name,
                                                  UserName = userMessage!.FromUser!.UserName,
                                                  Avatar = userMessage!.FromUser!.Avatar
                                              },
                                              ToUser = new MessageUserModel()
                                              {
                                                  ToUserId = user.ToUserId,
                                                  IsDeleted = user.IsDeleted,
                                                  IsRead = user.IsRead,
                                                  IsPin = user.IsPin
                                              }

                                          }).FirstOrDefaultAsync();

                // set Read the message for current user
                await Read(messageId, toUserId);

                result.Data = messageModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="emailOutboxModel"></param>
        /// <returns></returns>
        public async Task<Result<MessageModel>> Send(MessageModel messageModel, int currentUserId)
        {
            var result = new Result<MessageModel>();
            try
            {
                messageModel.IsDraft = false;
                // Add Or Update
                if (messageModel.Id > 0)
                {
                    result = await Update(messageModel, currentUserId);
                }
                else
                {
                    result = await Add(messageModel);
                }

                if (result.Succeeded && result.Data != null)
                {
                    try
                    {
                        await _messageNotificationService.NotifyMessageSentAsync(result.Data);
                    }
                    catch
                    {
                        // Notification failures must not fail the send path
                    }
                }

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="emailOutboxModel"></param>
        /// <returns></returns>
        public async Task<Result<MessageModel>> SaveDraft(MessageModel messageModel, int currentUserId)
        {
            var result = new Result<MessageModel>();
            try
            {
                messageModel.IsDraft = true;
                // Add Or Update
                if (messageModel.Id > 0)
                {
                    result = await Update(messageModel, currentUserId);
                }
                else
                {
                    result = await Add(messageModel);
                }

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageModel"></param>
        /// <returns></returns>
        public async Task<Result<MessageModel>> Add(MessageModel messageModel)
        {
            var result = new Result<MessageModel>();
            try
            {
                var dateTime = DateTime.UtcNow;
                bool isExist = await _queryRepository.Table<Message>().AnyAsync(x => x.Name == messageModel.Name && x.Email == messageModel.Email && x.Subject == messageModel.Subject && x.Content == messageModel.Content);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["MessageAlreadyExists"];
                    result.Errors.Add(new Error(nameof(messageModel.Subject), _sharedlocalizer["MessageAlreadyExists"]));
                    return result;
                }


                var message = new Message()
                {
                    MessageType = messageModel.MessageType,
                    IsDraft = messageModel.IsDraft,
                    IsDeleted = false,
                    Subject = messageModel.Subject,
                    Content = messageModel.Content,
                    RegisterDate = dateTime
                };

                if (messageModel.FromUserId != null)
                {
                    message.FromUserId = messageModel.FromUserId;
                }
                else
                {
                    message.Name = messageModel.Name;
                    message.Email = messageModel.Email;
                }


                await _commandRepository.InsertAsync(message);

                await _commandRepository.SaveChangesAsync();


                // Add Message Receivers

                foreach (var userId in messageModel.ToUserIds.Distinct())
                {
                    await _commandRepository.InsertAsync(new MessageUser()
                    {
                        MessageId = message.Id,
                        ToUserId = userId,
                        IsRead = false,
                        IsDeleted = false,
                        IsPin = false
                    });
                }

                // Add Message Attachments

                foreach (var attachmentId in messageModel.Attachments.Distinct())
                {
                    await _commandRepository.InsertAsync(new MessageAttachment()
                    {
                        MessageId = message.Id,
                        AttachmentId = attachmentId
                    });
                }

                await _commandRepository.SaveChangesAsync();

                messageModel.Id = message.Id;

                result.Data = messageModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageModel"></param>
        /// <param name="currentUserId"></param>
        /// <returns></returns>
        public async Task<Result<MessageModel>> Update(MessageModel messageModel, int currentUserId)
        {
            var result = new Result<MessageModel>();
            try
            {
                var dateTime = DateTime.UtcNow;
                if (messageModel.FromUserId == null)
                {
                    bool isExist = await _queryRepository.Table<Message>().AnyAsync(x => x.Email == messageModel.Email && x.Subject == messageModel.Subject && x.Name == messageModel.Name && x.Content == messageModel.Content);
                    if (isExist)
                    {
                        result.Status = ResultStatusEnum.ItsDuplicate;
                        result.Message = _sharedlocalizer["MessageAlreadyExists"];
                        result.Errors.Add(new Error(nameof(messageModel.Subject), _sharedlocalizer["MessageAlreadyExists"]));
                        return result;
                    }
                }

                var message = await _queryRepository.Table<Message>().Include(x => x.MessageUsers).FirstAsync(x => x.Id == messageModel.Id && x.FromUserId == currentUserId);
                if (message is null)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["MessageNotFound"];
                    result.Errors.Add(new Error(nameof(messageModel.Subject), _sharedlocalizer["MessageNotFound"]));
                    return result;
                }

                // if message was sent no longer allowed to edit
                if (!message.IsDraft)
                {

                    result.Status = ResultStatusEnum.IsNotAllowed;
                    result.Message = _sharedlocalizer["NotAllowedUpdateMessageSent"];
                    return result;
                }

                message.Subject = messageModel.Subject;
                message.Content = messageModel.Content;
                message.IsDraft = messageModel.IsDraft;
                _commandRepository.Update(message);


                // Update Users Receive Message
                var existedUsersIds = message.MessageUsers.Select(x => x.ToUserId);


                if (existedUsersIds != messageModel.ToUserIds)
                {

                    foreach (var user in message.MessageUsers)
                    {
                        _commandRepository.Delete(user);
                    }

                    foreach (var userId in messageModel.ToUserIds)
                    {
                        await _commandRepository.InsertAsync(new MessageUser()
                        {
                            MessageId = message.Id,
                            ToUserId = userId,
                            IsRead = false,
                            IsDeleted = false,
                            IsPin = false
                        });
                    }

                    await _commandRepository.SaveChangesAsync();
                }

                // Update Attachments
                var existedAttachmentIds = message.MessageAttachments.Select(x => x.AttachmentId);

                if (existedAttachmentIds != messageModel.Attachments)
                {
                    foreach (var attachment in message.MessageAttachments)
                    {
                        _commandRepository.Delete(attachment);
                    }

                    foreach (var attachmentId in messageModel.Attachments)
                    {
                        await _commandRepository.InsertAsync(new MessageAttachment()
                        {
                            MessageId = message.Id,
                            AttachmentId = attachmentId
                        });
                    }

                    await _commandRepository.SaveChangesAsync();
                }


                await _commandRepository.SaveChangesAsync();

                result.Data = messageModel;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result> DeleteDraft(int messageId, int currentUserId)
        {
            var result = new Result();
            try
            {
                var message = await _queryRepository.Table<Message>().FirstOrDefaultAsync(x => x.Id == messageId && x.FromUserId == currentUserId);
                if (message is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["MessageNotFound"];
                    return result;
                }
                if (!message.IsDraft)
                {
                    result.Status = ResultStatusEnum.IsNotAllowed;
                    result.Message = _sharedlocalizer["NotAllowedDeleteMessageSent"];
                    return result;
                }
                message.IsDeleted = true;

                _commandRepository.Update(message);
                await _commandRepository.SaveChangesAsync();

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }

        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        public async Task<Result> Delete(int messageId, int currentUserId)
        {
            var result = new Result();
            try
            {
                var messageUser = await _queryRepository.Table<MessageUser>().FirstOrDefaultAsync(x => x.MessageId == messageId && x.ToUserId == currentUserId);
                if (messageUser is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["MessageNotFound"];
                    return result;
                }
                messageUser.IsDeleted = true;

                _commandRepository.Update(messageUser);
                await _commandRepository.SaveChangesAsync();

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        public async Task<Result> Restore(int messageId, int currentUserId)
        {
            var result = new Result();
            try
            {
                var messageUser = await _queryRepository.Table<MessageUser>().FirstOrDefaultAsync(x => x.MessageId == messageId && x.ToUserId == currentUserId);
                if (messageUser is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["MessageNotFound"];
                    return result;
                }
                messageUser.IsDeleted = false;

                _commandRepository.Update(messageUser);
                await _commandRepository.SaveChangesAsync();

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        public async Task<Result> Pin(int messageId, int currentUserId)
        {
            var result = new Result();
            try
            {
                var messageUser = await _queryRepository.Table<MessageUser>().FirstOrDefaultAsync(x => x.MessageId == messageId && x.ToUserId == currentUserId);
                if (messageUser is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["MessageNotFound"];
                    return result;
                }
                messageUser.IsPin = !messageUser.IsPin;

                _commandRepository.Update(messageUser);
                await _commandRepository.SaveChangesAsync();

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <param name="currentUser"></param>
        /// <returns></returns>
        public async Task<Result> Read(int messageId, int currentUserId)
        {
            var result = new Result();
            try
            {
                var messageUser = await _queryRepository.Table<MessageUser>().FirstOrDefaultAsync(x => x.MessageId == messageId && x.ToUserId == currentUserId);
                if (messageUser is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["MessageNotFound"];
                    return result;
                }
                messageUser.IsRead = true;

                _commandRepository.Update(messageUser);
                await _commandRepository.SaveChangesAsync();

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="messageId"></param>
        /// <returns></returns>
        public async Task<Result> RemoveDraft(int messageId, int currentUserId)
        {
            var result = new Result();
            try
            {
                var message = await _queryRepository.Table<Message>().FirstOrDefaultAsync(x => x.Id == messageId && x.FromUserId == currentUserId);
                if (message is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["MessageNotFound"];
                    return result;
                }
                if (!message.IsDraft)
                {
                    result.Status = ResultStatusEnum.IsNotAllowed;
                    result.Message = _sharedlocalizer["NotAllowedDeleteMessageSent"];
                    return result;
                }


                var messageUser = _queryRepository.Table<MessageUser>().Where(x => x.Id == messageId);

                foreach (var user in messageUser)
                {
                    _commandRepository.Delete(user);
                }

                var messageAttachment = _queryRepository.Table<MessageAttachment>().Where(x => x.Id == messageId);

                foreach (var attachment in messageAttachment)
                {
                    _commandRepository.Delete(attachment);
                }

                _commandRepository.Delete(message);

                await _commandRepository.SaveChangesAsync();

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// Count unread private/contact/request inbox messages for a user.
        /// </summary>
        public async Task<Result<int>> GetUnreadCount(int toUserId)
        {
            var result = new Result<int>();
            try
            {
                var count = await (
                    from user in _queryRepository.Table<MessageUser>()
                    join message in _queryRepository.Table<Message>() on user.MessageId equals message.Id
                    where user.ToUserId == toUserId
                          && user.IsDeleted == false
                          && user.IsRead == false
                          && message.IsDraft == false
                          && message.IsDeleted == false
                          && message.MessageType != MessageType.Public
                    select user.Id
                ).CountAsync();

                result.Data = count;
                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        private static string StripHtmlPreview(string? html, int maxLength = 120)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;
            var text = Regex.Replace(html, "<[^>]+>", " ");
            text = WebUtility.HtmlDecode(text);
            text = Regex.Replace(text, @"\s+", " ").Trim();
            if (text.Length <= maxLength) return text;
            return text[..maxLength] + "…";
        }

        private static AuthorModel MapAuthor(Hydra.Auth.Domain.User? user)
        {
            if (user == null) return new AuthorModel();
            return new AuthorModel
            {
                Id = user.Id,
                Name = user.Name,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Avatar = user.Avatar
            };
        }

        /// <summary>
        /// Support conversations for staff, grouped by customer (logged-in request/private threads).
        /// </summary>
        public async Task<Result<List<ConversationModel>>> GetConversations(int staffUserId)
        {
            var result = new Result<List<ConversationModel>>();
            try
            {
                var inboxRows = await (
                    from mu in _queryRepository.Table<MessageUser>()
                    join m in _queryRepository.Table<Message>().Include(x => x.FromUser)
                        on mu.MessageId equals m.Id
                    where mu.ToUserId == staffUserId
                          && mu.IsDeleted == false
                          && m.IsDeleted == false
                          && m.IsDraft == false
                          && m.MessageType != MessageType.Public
                          && m.FromUserId != null
                          && m.FromUserId != staffUserId
                    select new
                    {
                        CustomerId = m.FromUserId!.Value,
                        m.Id,
                        m.Content,
                        m.RegisterDate,
                        mu.IsRead,
                        Direction = "inbox",
                        FromUser = m.FromUser
                    }
                ).ToListAsync();

                var sentRows = await (
                    from m in _queryRepository.Table<Message>().Include(x => x.MessageUsers).ThenInclude(x => x.ToUser)
                    where m.FromUserId == staffUserId
                          && m.IsDeleted == false
                          && m.IsDraft == false
                          && m.MessageType == MessageType.Private
                    from mu in m.MessageUsers
                    where mu.IsDeleted == false && mu.ToUserId != staffUserId
                    select new
                    {
                        CustomerId = mu.ToUserId,
                        m.Id,
                        m.Content,
                        m.RegisterDate,
                        IsRead = true,
                        Direction = "sent",
                        ToUser = mu.ToUser
                    }
                ).ToListAsync();

                var customerIds = inboxRows.Select(x => x.CustomerId)
                    .Concat(sentRows.Select(x => x.CustomerId))
                    .Distinct()
                    .ToList();

                var conversations = new List<ConversationModel>();

                foreach (var customerId in customerIds)
                {
                    var inboxForCustomer = inboxRows.Where(x => x.CustomerId == customerId).ToList();
                    var sentForCustomer = sentRows.Where(x => x.CustomerId == customerId).ToList();

                    var lastInbox = inboxForCustomer.OrderByDescending(x => x.RegisterDate).FirstOrDefault();
                    var lastSent = sentForCustomer.OrderByDescending(x => x.RegisterDate).FirstOrDefault();

                    DateTime? lastDate = null;
                    string? preview = null;
                    string? direction = null;

                    if (lastInbox != null && (lastSent == null || lastInbox.RegisterDate >= lastSent.RegisterDate))
                    {
                        lastDate = lastInbox.RegisterDate;
                        preview = StripHtmlPreview(lastInbox.Content);
                        direction = "inbox";
                    }
                    else if (lastSent != null)
                    {
                        lastDate = lastSent.RegisterDate;
                        preview = StripHtmlPreview(lastSent.Content);
                        direction = "sent";
                    }

                    var user = MapAuthor(lastInbox?.FromUser ?? lastSent?.ToUser);

                    conversations.Add(new ConversationModel
                    {
                        UserId = customerId,
                        User = user,
                        LastMessagePreview = preview,
                        LastMessageDate = lastDate,
                        LastMessageDirection = direction,
                        UnreadCount = inboxForCustomer.Count(x => !x.IsRead)
                    });
                }

                result.Data = conversations
                    .OrderByDescending(c => c.UnreadCount > 0)
                    .ThenByDescending(c => c.LastMessageDate)
                    .ToList();

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// Timeline between staff and one customer.
        /// </summary>
        public async Task<Result<ConversationDetailModel>> GetConversationDetail(int staffUserId, int customerUserId)
        {
            var result = new Result<ConversationDetailModel>();
            try
            {
                if (customerUserId <= 0)
                {
                    result.Status = ResultStatusEnum.IsNotAllowed;
                    result.Message = _sharedlocalizer["InvalidCustomer"];
                    return result;
                }

                var inboxMessages = await (
                    from mu in _queryRepository.Table<MessageUser>()
                    join m in _queryRepository.Table<Message>()
                            .Include(x => x.FromUser)
                            .Include(x => x.MessageAttachments)
                        on mu.MessageId equals m.Id
                    where mu.ToUserId == staffUserId
                          && mu.IsDeleted == false
                          && m.IsDeleted == false
                          && m.IsDraft == false
                          && m.MessageType != MessageType.Public
                          && m.FromUserId == customerUserId
                    select new ConversationMessageModel
                    {
                        Id = m.Id,
                        MessageType = m.MessageType,
                        Subject = m.Subject,
                        Content = m.Content,
                        RegisterDate = m.RegisterDate,
                        FromUserId = m.FromUserId,
                        FromUser = m.FromUser == null ? null : new AuthorModel
                        {
                            Id = m.FromUser.Id,
                            Name = m.FromUser.Name,
                            UserName = m.FromUser.UserName ?? string.Empty,
                            Email = m.FromUser.Email ?? string.Empty,
                            Avatar = m.FromUser.Avatar
                        },
                        Direction = "inbox",
                        IsRead = mu.IsRead,
                        HaveAttachment = m.MessageAttachments.Any(),
                        Attachments = m.MessageAttachments.Select(a => a.AttachmentId).ToList()
                    }
                ).ToListAsync();

                var sentMessages = await (
                    from m in _queryRepository.Table<Message>()
                            .Include(x => x.FromUser)
                            .Include(x => x.MessageUsers)
                            .Include(x => x.MessageAttachments)
                    where m.FromUserId == staffUserId
                          && m.IsDeleted == false
                          && m.IsDraft == false
                          && m.MessageType == MessageType.Private
                          && m.MessageUsers.Any(mu => mu.ToUserId == customerUserId && mu.IsDeleted == false)
                    select new ConversationMessageModel
                    {
                        Id = m.Id,
                        MessageType = m.MessageType,
                        Subject = m.Subject,
                        Content = m.Content,
                        RegisterDate = m.RegisterDate,
                        FromUserId = m.FromUserId,
                        FromUser = m.FromUser == null ? null : new AuthorModel
                        {
                            Id = m.FromUser.Id,
                            Name = m.FromUser.Name,
                            UserName = m.FromUser.UserName ?? string.Empty,
                            Email = m.FromUser.Email ?? string.Empty,
                            Avatar = m.FromUser.Avatar
                        },
                        Direction = "sent",
                        IsRead = true,
                        HaveAttachment = m.MessageAttachments.Any(),
                        Attachments = m.MessageAttachments.Select(a => a.AttachmentId).ToList()
                    }
                ).ToListAsync();

                var messages = inboxMessages.Concat(sentMessages)
                    .OrderBy(m => m.RegisterDate)
                    .ThenBy(m => m.Id)
                    .ToList();

                var customer = messages.FirstOrDefault(m => m.Direction == "inbox")?.FromUser;
                if (customer == null)
                {
                    var toUser = await _queryRepository.Table<MessageUser>()
                        .Include(x => x.ToUser)
                        .Where(x => x.ToUserId == customerUserId)
                        .Select(x => x.ToUser)
                        .FirstOrDefaultAsync();
                    customer = MapAuthor(toUser);
                }

                var last = messages.LastOrDefault();
                result.Data = new ConversationDetailModel
                {
                    Conversation = new ConversationModel
                    {
                        UserId = customerUserId,
                        User = customer,
                        LastMessagePreview = last != null ? StripHtmlPreview(last.Content) : null,
                        LastMessageDate = last?.RegisterDate,
                        LastMessageDirection = last?.Direction,
                        UnreadCount = inboxMessages.Count(m => !m.IsRead)
                    },
                    Messages = messages
                };

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// Mark unread inbox messages from a customer as read for staff.
        /// </summary>
        public async Task<Result> ReadConversation(int staffUserId, int customerUserId)
        {
            var result = new Result();
            try
            {
                var unread = await (
                    from mu in _queryRepository.Table<MessageUser>()
                    join m in _queryRepository.Table<Message>() on mu.MessageId equals m.Id
                    where mu.ToUserId == staffUserId
                          && mu.IsDeleted == false
                          && mu.IsRead == false
                          && m.IsDeleted == false
                          && m.IsDraft == false
                          && m.FromUserId == customerUserId
                    select mu
                ).ToListAsync();

                if (unread.Count == 0) return result;

                foreach (var mu in unread)
                {
                    mu.IsRead = true;
                    _commandRepository.Update(mu);
                }

                await _commandRepository.SaveChangesAsync();
                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        /// <summary>
        /// Attachment files for a message the user can access (as sender or recipient).
        /// </summary>
        public async Task<Result<List<MessageAttachmentFileModel>>> GetMyMessageAttachments(int userId, int messageId)
        {
            var result = new Result<List<MessageAttachmentFileModel>>();
            try
            {
                if (messageId <= 0 || userId <= 0)
                {
                    result.Status = ResultStatusEnum.IsNotAllowed;
                    result.Message = _sharedlocalizer["InvalidRequest"];
                    return result;
                }

                var canAccess = await _queryRepository.Table<Message>()
                    .AnyAsync(m =>
                        m.Id == messageId
                        && m.IsDeleted == false
                        && (
                            m.FromUserId == userId
                            || m.MessageUsers.Any(mu => mu.ToUserId == userId && mu.IsDeleted == false)
                        ));

                if (!canAccess)
                {
                    result.Status = ResultStatusEnum.IsNotAllowed;
                    result.Message = _sharedlocalizer["AccessDenied"];
                    return result;
                }

                var attachmentIds = await _queryRepository.Table<MessageAttachment>()
                    .Where(a => a.MessageId == messageId)
                    .Select(a => a.AttachmentId)
                    .ToListAsync();

                if (attachmentIds.Count == 0)
                {
                    result.Data = new List<MessageAttachmentFileModel>();
                    return result;
                }

                result.Data = await _queryRepository.Table<FileUpload>()
                    .Where(f => attachmentIds.Contains(f.Id))
                    .Select(f => new MessageAttachmentFileModel
                    {
                        Id = f.Id,
                        FileName = f.FileName,
                        Directory = f.Directory,
                        Extension = f.Extension,
                        Size = f.Size,
                        Thumbnail = f.Thumbnail
                    })
                    .ToListAsync();

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

    }
}