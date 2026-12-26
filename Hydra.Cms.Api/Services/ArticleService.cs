using EFCoreSecondLevelCacheInterceptor;
using Hydra.Cms.Core.Domain;
using Hydra.Cms.Core.Interfaces;
using Hydra.Cms.Core.Models;
using Hydra.Kernel.Extension;
using Hydra.Kernel.Interface;
using Hydra.Kernel.GeneralModels;
using Microsoft.EntityFrameworkCore;


using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Cms.Api.Services
{
    public class ArticleService : IArticleService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly ITagService _tagService;
        private readonly ITopicService _topicService;
        private readonly ISiteSettingsService _sittingService;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;

        public ArticleService(IQueryRepository queryRepository, ICommandRepository commandRepository, ITagService tagService, ITopicService topicService, ISiteSettingsService sittingService, IStringLocalizer<SharedResource> sharedlocalizer)
        {
            _sharedlocalizer = sharedlocalizer;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _tagService = tagService;
            _topicService = topicService;
            _sittingService = sittingService;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<ArticleModel>>> GetListForVisitors(string? searchInput, string? categoryName, string? tagName, int pageIndex, int pageSize, string? sortBy = null)
        {
            var result = new Result<PaginatedList<ArticleModel>>();
            try
            {
                var dateNow = DateTime.UtcNow;

                var query = _queryRepository.Table<Article>()
                    .AsNoTracking()
                    .Where(x => !x.IsDeleted && !x.IsDraft && x.PublishDate <= dateNow);

                if (!string.IsNullOrWhiteSpace(searchInput))
                {
                    var trimmedSearch = searchInput.Trim();
                    query = query.Where(x => x.Subject.Contains(trimmedSearch) || x.Body.Contains(trimmedSearch));
                }
                if (!string.IsNullOrWhiteSpace(categoryName))
                {
                    var category = await _topicService.GetByTitle(categoryName.Trim());
                    if (category.Succeeded && category.Data != null && category.Data.Id > 0)
                    {
                        var topicId = category.Data.Id;
                        query = query.Where(x => x.ArticleTopics.Any(c => c.TopicId == topicId));
                    }
                    else
                    {
                        query = query.Where(_ => false);
                    }
                }
                if (!string.IsNullOrWhiteSpace(tagName))
                {
                    var tag = await _tagService.GetByTitle(tagName.Trim());
                    if (tag.Succeeded && tag.Data != null && tag.Data.Id > 0)
                    {
                        var tagId = tag.Data.Id;
                        query = query.Where(x => x.ArticleTags.Any(c => c.TagId == tagId));
                    }
                    else
                    {
                        query = query.Where(_ => false);
                    }
                }

                if (pageIndex <= 0)
                {
                    pageIndex = 1;
                }

                if (pageSize <= 0)
                {
                    pageSize = _sittingService.GetSettings()?.Data?.NumberOfPostsPerList ?? 0;
                    pageSize = pageSize <= 0 ? 9 : pageSize;
                }

                var itemsCount = await query.CountAsync();

                var isPopular = string.Equals(sortBy, "popular", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(sortBy, "views", StringComparison.OrdinalIgnoreCase);

                var orderedQuery = isPopular
                    ? query
                        .OrderByDescending(x => x.IsPinned)
                        .ThenByDescending(x => x.ViewCount)
                        .ThenByDescending(x => x.PublishDate)
                    : query
                        .OrderByDescending(x => x.IsPinned)
                        .ThenByDescending(x => x.PublishDate)
                        .ThenByDescending(x => x.RegisterDate);

                var listItems = await orderedQuery
                    .ToPaginatedQuery(pageIndex - 1, pageSize)
                    .Select(article => new ArticleModel()
                    {
                        Id = article.Id,
                        Subject = article.Subject,
                        Body = article.Body,
                        PreviewImageId = article.PreviewImageId,
                        PreviewImage = article.PreviewImage != null
                            ? new FileStorage.Core.Models.FileUploadModel
                            {
                                Id = article.PreviewImage.Id,
                                FileName = article.PreviewImage.FileName,
                                Thumbnail = article.PreviewImage.Thumbnail,
                                Directory = article.PreviewImage.Directory,
                                Alt = article.PreviewImage.Alt,
                                Extension = article.PreviewImage.Extension,
                            }
                            : null,
                        PreviewImageUrl = article.PreviewImageUrl,
                        PublishDate = article.PublishDate,
                        EditDate = article.EditDate,
                        RegisterDate = article.RegisterDate,
                        IsPinned = article.IsPinned,
                        IsDraft = article.IsDraft,
                        IsDeleted = article.IsDeleted,
                        MetaTitle = article.MetaTitle,
                        MetaDescription = article.MetaDescription,
                        MetaKeywords = article.MetaKeywords,
                        ViewCount = article.ViewCount,
                        WriterId = article.WriterId,
                        EditorId = article.EditorId,
                        Writer = new AuthorModel()
                        {
                            Id = article.Writer.Id,
                            Name = article.Writer.Name,
                            UserName = article.Writer.UserName,
                            Avatar = article.Writer.Avatar
                        },
                        Editor = article.Editor != null
                            ? new AuthorModel()
                            {
                                Id = article.Editor.Id,
                                Name = article.Editor.Name ?? "",
                                UserName = article.Editor.UserName ?? "",
                                Avatar = article.Editor.Avatar ?? ""
                            }
                            : null,
                        TopicsIds = article.Topics.Select(x => x.Id).ToList(),
                        Topics = article.Topics.Select(x => x.Title).ToList(),
                        Tags = article.Tags.Select(x => x.Title).ToList()
                    })
                    .Cacheable()
                    .ToListAsync();

                result.Data = new PaginatedList<ArticleModel>(listItems, itemsCount, pageIndex, pageSize);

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
        public async Task<Result<List<ArticleModel>>> GetRelatedForVisitors(int articleId, int takeCount)
        {
            var result = new Result<List<ArticleModel>>();
            try
            {
                var dateNow = DateTime.UtcNow;
                var safeTake = takeCount <= 0 ? 3 : takeCount;

                var topicIds = await _queryRepository.Table<ArticleTopic>()
                    .AsNoTracking()
                    .Where(x => x.ArticleId == articleId)
                    .Select(x => x.TopicId)
                    .ToListAsync();

                var baseQuery = _queryRepository.Table<Article>()
                    .AsNoTracking()
                    .Where(x => !x.IsDeleted && !x.IsDraft && x.PublishDate <= dateNow && x.Id != articleId);

                var prioritizedQuery = topicIds.Count > 0
                    ? baseQuery
                        .OrderByDescending(x => x.ArticleTopics.Any(c => topicIds.Contains(c.TopicId)))
                        .ThenByDescending(x => x.IsPinned)
                        .ThenByDescending(x => x.PublishDate)
                        .ThenByDescending(x => x.RegisterDate)
                    : baseQuery
                        .OrderByDescending(x => x.IsPinned)
                        .ThenByDescending(x => x.PublishDate)
                        .ThenByDescending(x => x.RegisterDate);

                var listItems = await prioritizedQuery
                    .Take(safeTake)
                    .Select(article => new ArticleModel()
                    {
                        Id = article.Id,
                        Subject = article.Subject,
                        Body = article.Body,
                        PreviewImageId = article.PreviewImageId,
                        PreviewImage = article.PreviewImage != null
                            ? new FileStorage.Core.Models.FileUploadModel
                            {
                                Id = article.PreviewImage.Id,
                                FileName = article.PreviewImage.FileName,
                                Thumbnail = article.PreviewImage.Thumbnail,
                                Directory = article.PreviewImage.Directory,
                                Alt = article.PreviewImage.Alt,
                                Extension = article.PreviewImage.Extension,
                            }
                            : null,
                        PreviewImageUrl = article.PreviewImageUrl,
                        PublishDate = article.PublishDate,
                        EditDate = article.EditDate,
                        RegisterDate = article.RegisterDate,
                        IsPinned = article.IsPinned,
                        MetaTitle = article.MetaTitle,
                        MetaDescription = article.MetaDescription,
                        MetaKeywords = article.MetaKeywords,
                        ViewCount = article.ViewCount,
                        WriterId = article.WriterId,
                        EditorId = article.EditorId,
                        Writer = new AuthorModel()
                        {
                            Id = article.Writer.Id,
                            Name = article.Writer.Name,
                            UserName = article.Writer.UserName,
                            Avatar = article.Writer.Avatar
                        },
                        Editor = article.Editor != null
                            ? new AuthorModel()
                            {
                                Id = article.Editor.Id,
                                Name = article.Editor.Name ?? "",
                                UserName = article.Editor.UserName ?? "",
                                Avatar = article.Editor.Avatar ?? ""
                            }
                            : null,
                        TopicsIds = article.Topics.Select(x => x.Id).ToList(),
                        Topics = article.Topics.Select(x => x.Title).ToList(),
                        Tags = article.Tags.Select(x => x.Title).ToList()
                    })
                    .Cacheable()
                    .ToListAsync();

                result.Data = listItems;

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
        public async Task<Result<ArticleModel>> GetTopForVisitors()
        {
            var result = new Result<ArticleModel>();
            try
            {
                var dateNow = DateTime.UtcNow;

                var article = await _queryRepository.Table<Article>()
                    .AsNoTracking()
                    .Where(x => !x.IsDeleted && !x.IsDraft && x.PublishDate <= dateNow)
                    .OrderByDescending(x => x.IsPinned)
                    .ThenByDescending(x => x.PublishDate)
                    .ThenByDescending(x => x.RegisterDate)
                    .Select(article => new ArticleModel()
                    {
                        Id = article.Id,
                        Subject = article.Subject,
                        Body = article.Body,
                        PreviewImageId = article.PreviewImageId,
                        PreviewImage = article.PreviewImage != null
                            ? new FileStorage.Core.Models.FileUploadModel
                            {
                                Id = article.PreviewImage.Id,
                                FileName = article.PreviewImage.FileName,
                                Thumbnail = article.PreviewImage.Thumbnail,
                                Directory = article.PreviewImage.Directory,
                                Alt = article.PreviewImage.Alt,
                                Extension = article.PreviewImage.Extension,
                            }
                            : null,
                        PreviewImageUrl = article.PreviewImageUrl,
                        PublishDate = article.PublishDate,
                        EditDate = article.EditDate,
                        RegisterDate = article.RegisterDate,
                        IsPinned = article.IsPinned,
                        MetaTitle = article.MetaTitle,
                        MetaDescription = article.MetaDescription,
                        MetaKeywords = article.MetaKeywords,
                        ViewCount = article.ViewCount,
                        WriterId = article.WriterId,
                        EditorId = article.EditorId,
                        Writer = new AuthorModel()
                        {
                            Id = article.Writer.Id,
                            Name = article.Writer.Name,
                            UserName = article.Writer.UserName,
                            Avatar = article.Writer.Avatar
                        },
                        Editor = article.Editor != null
                            ? new AuthorModel()
                            {
                                Id = article.Editor.Id,
                                Name = article.Editor.Name ?? "",
                                UserName = article.Editor.UserName ?? "",
                                Avatar = article.Editor.Avatar ?? ""
                            }
                            : null,
                        TopicsIds = article.Topics.Select(x => x.Id).ToList(),
                        Topics = article.Topics.Select(x => x.Title).ToList(),
                        Tags = article.Tags.Select(x => x.Title).ToList()
                    })
                    .Cacheable()
                    .FirstOrDefaultAsync();

                if (article == null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    return result;
                }

                result.Data = article;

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
        public async Task<Result<ArticleModel>> GetByIdForVisitors(int id)
        {
            var result = new Result<ArticleModel>();
            try
            {
                var dateNow = DateTime.UtcNow;

                var article = await _queryRepository.Table<Article>()
                    .AsNoTracking()
                    .Where(x => !x.IsDeleted && !x.IsDraft && x.Id == id && x.PublishDate <= dateNow)
                    .Select(article => new ArticleModel()
                    {
                        Id = article.Id,
                        Subject = article.Subject,
                        Body = article.Body,
                        PreviewImageId = article.PreviewImageId,
                        PreviewImage = article.PreviewImage != null
                            ? new FileStorage.Core.Models.FileUploadModel
                            {
                                Id = article.PreviewImage.Id,
                                FileName = article.PreviewImage.FileName,
                                Thumbnail = article.PreviewImage.Thumbnail,
                                Directory = article.PreviewImage.Directory,
                                Alt = article.PreviewImage.Alt,
                                Extension = article.PreviewImage.Extension,
                            }
                            : null,
                        PreviewImageUrl = article.PreviewImageUrl,
                        PublishDate = article.PublishDate,
                        EditDate = article.EditDate,
                        RegisterDate = article.RegisterDate,
                        IsPinned = article.IsPinned,
                        MetaTitle = article.MetaTitle,
                        MetaDescription = article.MetaDescription,
                        MetaKeywords = article.MetaKeywords,
                        ViewCount = article.ViewCount,
                        WriterId = article.WriterId,
                        EditorId = article.EditorId,
                        Writer = new AuthorModel()
                        {
                            Id = article.Writer.Id,
                            Name = article.Writer.Name,
                            UserName = article.Writer.UserName,
                            Avatar = article.Writer.Avatar
                        },
                        Editor = article.Editor != null
                            ? new AuthorModel()
                            {
                                Id = article.Editor.Id,
                                Name = article.Editor.Name ?? "",
                                UserName = article.Editor.UserName ?? "",
                                Avatar = article.Editor.Avatar ?? ""
                            }
                            : null,
                        TopicsIds = article.Topics.Select(x => x.Id).ToList(),
                        Topics = article.Topics.Select(x => x.Title).ToList(),
                        Tags = article.Tags.Select(x => x.Title).ToList()
                    })
                    .FirstOrDefaultAsync();

                if (article == null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    return result;
                }

                result.Data = article;

                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        public async Task<Result<List<ArticleSitemapItemModel>>> GetArticlesForSitemap()
        {
            var result = new Result<List<ArticleSitemapItemModel>>();
            try
            {
                var dateNow = DateTime.UtcNow;
                result.Data = await _queryRepository.Table<Article>()
                    .AsNoTracking()
                    .Where(x => !x.IsDeleted && !x.IsDraft && x.PublishDate <= dateNow)
                    .OrderByDescending(x => x.PublishDate)
                    .ThenByDescending(x => x.Id)
                    .Select(x => new ArticleSitemapItemModel
                    {
                        Id = x.Id,
                        Subject = x.Subject,
                        PublishDate = x.PublishDate,
                        EditDate = x.EditDate,
                        RegisterDate = x.RegisterDate,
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
        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<ArticleModel>>> GetList(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<ArticleModel>>();
            try
            {
                var list = await (from article in _queryRepository.Table<Article>().Include(x => x.Writer).Include(x => x.Editor).Where(x => !x.IsDeleted)
                                  select new ArticleModel()
                                  {
                                      Id = article.Id,
                                      Subject = article.Subject,
                                      Body = article.Body,
                                      PreviewImageId = article.PreviewImageId,
                                      PreviewImageUrl = article.PreviewImageUrl,
                                      PublishDate = article.PublishDate,
                                      EditDate = article.EditDate,
                                      RegisterDate = article.RegisterDate,
                                      WriterId = article.WriterId,
                                      EditorId = article.EditorId,
                                      Writer = new AuthorModel()
                                      {
                                          Id = article.Writer.Id,
                                          Name = article.Writer.Name,
                                          UserName = article.Writer.UserName,
                                          Avatar = article.Writer.Avatar
                                      },
                                      Editor = new AuthorModel()
                                      {
                                          Id = article.Editor!.Id,
                                          Name = article.Editor!.Name ?? "",
                                          UserName = article.Editor!.UserName ?? "",
                                          Avatar = article.Editor!.Avatar ?? ""
                                      },
                                      IsDraft = article.IsDraft,
                                      IsPinned = article.IsPinned,
                                      MetaTitle = article.MetaTitle,
                                      MetaDescription = article.MetaDescription,
                                      MetaKeywords = article.MetaKeywords,
                                      ViewCount = article.ViewCount,
                                      Tags = article.Tags.Select(x => x.Title).ToList(),
                                      TopicsIds = article.Topics.Select(x => x.Id).ToList()

                                  }).OrderByDescending(x => x.IsPinned).ThenByDescending(x => x.PublishDate)
                                  .ToPaginatedListAsync(dataGrid, new[] { "Subject" });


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
        public async Task<Result<PaginatedList<ArticleModel>>> GetTrashList(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<ArticleModel>>();
            try
            {
                var list = await (from article in _queryRepository.Table<Article>().Where(x => x.IsDeleted).Include(x => x.Writer).Include(x => x.Editor)
                                  select new ArticleModel()
                                  {
                                      Id = article.Id,
                                      Subject = article.Subject,
                                      Body = article.Body,
                                      PreviewImageId = article.PreviewImageId,
                                      PreviewImageUrl = article.PreviewImageUrl,
                                      PublishDate = article.PublishDate,
                                      EditDate = article.EditDate,
                                      RegisterDate = article.RegisterDate,
                                      WriterId = article.WriterId,
                                      EditorId = article.EditorId,
                                      Writer = new AuthorModel()
                                      {
                                          Id = article.Writer.Id,
                                          Name = article.Writer.Name,
                                          UserName = article.Writer.UserName,
                                          Avatar = article.Writer.Avatar
                                      },
                                      Editor = new AuthorModel()
                                      {
                                          Id = article.Editor!.Id,
                                          Name = article.Editor!.Name ?? "",
                                          UserName = article.Editor!.UserName ?? "",
                                          Avatar = article.Editor!.Avatar ?? ""
                                      },
                                      IsPinned = article.IsPinned,
                                      IsDraft = article.IsDraft,
                                      MetaTitle = article.MetaTitle,
                                      MetaDescription = article.MetaDescription,
                                      MetaKeywords = article.MetaKeywords,
                                      ViewCount = article.ViewCount,
                                      Tags = article.Tags.Select(x => x.Title).ToList(),
                                      TopicsIds = article.Topics.Select(x => x.Id).ToList()

                                  }).ToPaginatedListAsync(dataGrid);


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
        public async Task<Result<ArticleModel>> GetById(int id)
        {
            var result = new Result<ArticleModel>();
            var article = await _queryRepository.Table<Article>().Include(x => x.Writer).Include(x => x.Editor).Include(x => x.Tags).Include(x => x.Topics).Where(x => x.Id == id)
                .FirstOrDefaultAsync();

            if (article == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ArticleNotFound"];
                return result;
            }

            var articleModel = new ArticleModel()
            {
                Id = article.Id,
                Subject = article.Subject,
                Body = article.Body,
                PreviewImageId = article.PreviewImageId,
                PreviewImageUrl = article.PreviewImageUrl,
                PublishDate = article.PublishDate,
                RegisterDate = article.RegisterDate,
                EditDate = article.EditDate,
                WriterId = article.WriterId,
                EditorId = article.EditorId,
                Writer = new AuthorModel()
                {
                    Id = article.Writer.Id,
                    Name = article.Writer.Name,
                    UserName = article.Writer.UserName,
                    Avatar = article.Writer.Avatar
                },
                Editor = new AuthorModel()
                {
                    Id = article.Editor?.Id ?? 0,
                    Name = article.Editor?.Name,
                    UserName = article.Editor?.UserName,
                    Avatar = article.Editor?.Avatar
                },
                IsPinned = article.IsPinned,
                IsDraft = article.IsDraft,
                MetaTitle = article.MetaTitle,
                MetaDescription = article.MetaDescription,
                MetaKeywords = article.MetaKeywords,
                ViewCount = article.ViewCount,
                Tags = article.Tags.Select(x => x.Title).ToList(),
                TopicsIds = article.Topics.Select(x => x.Id).ToList()
            };
            result.Data = articleModel;

            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="articleModel"></param>
        /// <returns></returns>
        public async Task<Result<ArticleModel>> Add(ArticleModel articleModel)
        {
            var result = new Result<ArticleModel>();
            try
            {
                bool isExist = await _queryRepository.Table<Article>().AnyAsync(x => x.Subject == articleModel.Subject);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["SubjectAlreadyExists"];
                    result.Errors.Add(new Error(nameof(articleModel.Subject), _sharedlocalizer["SubjectAlreadyExists"]));
                    return result;
                }
                var tags = articleModel.Tags.ToArray();
                await _tagService.Add(tags);

                var article = new Article()
                {
                    Subject = articleModel.Subject,
                    Body = articleModel.Body,
                    PublishDate = articleModel.PublishDate,
                    RegisterDate = DateTime.UtcNow,
                    WriterId = articleModel.WriterId,
                    IsDraft = articleModel.IsDraft,
                    PreviewImageId = articleModel.PreviewImageId,
                    PreviewImageUrl = articleModel.PreviewImageUrl,
                    MetaTitle = articleModel.MetaTitle,
                    MetaDescription = articleModel.MetaDescription,
                    MetaKeywords = articleModel.MetaKeywords,
                    ViewCount = 0,
                    IsPinned = articleModel.IsPinned
                };

                await _commandRepository.InsertAsync(article);

                await _commandRepository.SaveChangesAsync();

                article.Tags = _queryRepository.Table<Tag>().Where(x => articleModel.Tags.Contains(x.Title)).ToList();
                article.Topics = _queryRepository.Table<Topic>().Where(x => articleModel.TopicsIds.Contains(x.Id)).ToList();


                await _commandRepository.SaveChangesAsync();

                articleModel.Id = article.Id;

                result.Data = articleModel;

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
        /// <param name="articleModel"></param>
        /// <returns></returns>
        public async Task<Result<ArticleModel>> Update(ArticleModel articleModel)
        {
            var result = new Result<ArticleModel>();
            try
            {
                var article = await _queryRepository.Table<Article>().AsNoTracking().FirstAsync(x => x.Id == articleModel.Id);
                if (article is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["ArticleNotFound"];
                    return result;
                }
                bool isExist = await _queryRepository.Table<Article>().AnyAsync(x => x.Id != articleModel.Id && x.Subject == articleModel.Subject);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["SubjectAlreadyExists"];
                    result.Errors.Add(new Error(nameof(articleModel.Subject), _sharedlocalizer["SubjectAlreadyExists"]));
                    return result;
                }
                var tags = articleModel.Tags.ToArray();

                await _tagService.Add(tags);

                article.Subject = articleModel.Subject;
                article.Body = articleModel.Body;
                article.EditorId = articleModel.EditorId;
                article.PublishDate = articleModel.PublishDate;
                article.EditDate = DateTime.UtcNow;
                article.IsDraft = articleModel.IsDraft;
                article.PreviewImageId = articleModel.PreviewImageId;
                article.PreviewImageUrl = articleModel.PreviewImageUrl;
                article.MetaTitle = articleModel.MetaTitle;
                article.MetaDescription = articleModel.MetaDescription;
                article.MetaKeywords = articleModel.MetaKeywords;
                article.IsPinned = articleModel.IsPinned;

                await _commandRepository.SaveChangesAsync();

                var newTagIds = (await _tagService.GetListByTitle(articleModel.Tags.ToArray())).Data.Select(x => x.Id).ToArray();

                // remove then add new relationship
                await UpdateArticleTopic(article.Id, articleModel.TopicsIds.ToArray());

                // remove then add new relationship
                await UpdateArticleTags(article.Id, newTagIds);

                _commandRepository.Update(article);
                await _commandRepository.SaveChangesAsync();


                result.Data = articleModel;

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
        /// <param name="userId"></param>
        /// <param name="roleIds"></param>
        /// <returns></returns>
        public async Task<Result> UpdateArticleTags(int articleId, int[] newTags)
        {
            var result = new Result();
            try
            {
                var articleTags = _queryRepository.Table<ArticleTag>().Where(x => x.ArticleId == articleId).ToList();

                var currentTags = articleTags.Select(x => x.TagId).ToArray();

                if (!newTags.SequenceEqual(currentTags))
                {
                    foreach (var articleTag in articleTags)
                    {
                        _commandRepository.Delete(articleTag);
                    }
                    foreach (var tag in newTags)
                    {
                        await _commandRepository.InsertAsync(new ArticleTag()
                        {
                            ArticleId = articleId,
                            TagId = tag
                        });
                    }
                    await _commandRepository.SaveChangesAsync();
                }
                return result;
            }
            catch (Exception e)
            {
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = e.Message;
                return result;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="roleIds"></param>
        /// <returns></returns>
        public async Task<Result> UpdateArticleTopic(int articleId, int[] newTopics)
        {
            var result = new Result();
            try
            {
                var articleTopics = _queryRepository.Table<ArticleTopic>().Where(x => x.ArticleId == articleId).ToList();

                var currentTopics = articleTopics.Select(x => x.TopicId).ToArray();

                if (!newTopics.SequenceEqual(currentTopics))
                {
                    foreach (var articleTopic in articleTopics)
                    {
                        _commandRepository.Delete(articleTopic);
                    }
                    foreach (var topic in newTopics)
                    {
                        await _commandRepository.InsertAsync(new ArticleTopic()
                        {
                            ArticleId = articleId,
                            TopicId = topic
                        });
                    }
                    await _commandRepository.SaveChangesAsync();
                }
                return result;
            }
            catch (Exception e)
            {
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = e.Message;
                return result;
            }
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result> Pin(int id)
        {
            var result = new Result();
            var article = await _queryRepository.Table<Article>().FirstOrDefaultAsync(x => x.Id == id);
            if (article is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ArticleNotFound"];
                return result;
            }

            article.IsPinned = !article.IsPinned;

            _commandRepository.Update(article);
            await _commandRepository.SaveChangesAsync();

            return result;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result> Delete(int id)
        {
            var result = new Result();
            var article = await _queryRepository.Table<Article>().FirstOrDefaultAsync(x => x.Id == id);
            if (article is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ArticleNotFound"];
                return result;
            }

            article.IsDeleted = true;

            _commandRepository.Update(article);
            await _commandRepository.SaveChangesAsync();

            return result;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result> Restore(int id)
        {
            var result = new Result();
            var article = await _queryRepository.Table<Article>().FirstOrDefaultAsync(x => x.Id == id);
            if (article is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ArticleNotFound"];
                return result;
            }

            article.IsDeleted = false;

            _commandRepository.Update(article);
            await _commandRepository.SaveChangesAsync();

            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result> Remove(int id)
        {
            var result = new Result();
            var article = await _queryRepository.Table<Article>().FirstOrDefaultAsync(x => x.Id == id);
            if (article is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ArticleNotFound"];
                return result;
            }

            _commandRepository.Delete(article);

            await _commandRepository.SaveChangesAsync();

            return result;
        }

        public async Task<Result<int>> IncrementViewCount(int id)
        {
            var result = new Result<int>();
            try
            {
                var article = await _queryRepository.Table<Article>()
                    .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted && !x.IsDraft);

                if (article == null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["ArticleNotFound"];
                    return result;
                }

                article.ViewCount += 1;
                _commandRepository.Update(article);
                await _commandRepository.SaveChangesAsync();

                result.Data = article.ViewCount;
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