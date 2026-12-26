using Hydra.Cms.Core.Domain;
using Hydra.Cms.Core.Interfaces;
using Hydra.Cms.Core.Models;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Extension;

using Microsoft.EntityFrameworkCore;
using Hydra.Kernel.Interface;


using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Cms.Api.Services
{
    public class PageService : IPageService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly ITagService _tagService;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;

        public PageService(IQueryRepository queryRepository, ICommandRepository commandRepository, ITagService tagService, IStringLocalizer<SharedResource> sharedlocalizer)
        {
            _sharedlocalizer = sharedlocalizer;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _tagService = tagService;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        public async Task<Result<PaginatedList<PageModel>>> GetList(GridDataBound dataGrid)
        {
            var result = new Result<PaginatedList<PageModel>>();

            var list = await (from page in _queryRepository.Table<Page>()
                                  .Include(x => x.Writer)
                                  .Include(x => x.Editor)
                                  .Include(x => x.PageTags)
                                  .ThenInclude(x => x.Tag)
                              select new PageModel()
                              {
                                  Id = page.Id,
                                  Subject = page.Subject,
                                  Body = page.Body,
                                  PageTitle = page.PageTitle,
                                  EditDate = page.EditDate,
                                  RegisterDate = page.RegisterDate,
                                  WriterId = page.WriterId,
                                  EditorId = page.EditorId,
                                  Writer = new AuthorModel()
                                  {
                                      Id = page.Writer.Id,
                                      Name = page.Writer.Name,
                                      UserName = page.Writer.UserName,
                                      Avatar = page.Writer.Avatar
                                  },
                                  Editor = new AuthorModel()
                                  {
                                      Id = page.Editor!.Id,
                                      Name = page.Editor!.Name ?? "",
                                      UserName = page.Editor!.UserName ?? "",
                                      Avatar = page.Editor!.Avatar ?? ""
                                  },
                                  Tags = page.PageTags.Select(x => x.Tag.Title).ToList(),

                              }).OrderByDescending(x=>x.RegisterDate)
                              .ToPaginatedListAsync(dataGrid, new[] { "Subject", "PageTitle" });


            result.Data = list;

            return result;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<Result<PageModel>> GetById(int id)
        {
            var result = new Result<PageModel>();
            var page = await _queryRepository.Table<Page>()
                .Include(x => x.Writer)
                .Include(x => x.Editor)
                .Include(x => x.PageTags)
                .ThenInclude(x => x.Tag)
                .Where(x => x.Id == id)
                .FirstOrDefaultAsync();

            if (page == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["PageNotFound"];
                return result;
            }

            result.Data = MapToModel(page);
            return result;
        }

        public async Task<Result<PageModel>> GetByPageTitle(string pageTitle)
        {
            var result = new Result<PageModel>();
            if (string.IsNullOrWhiteSpace(pageTitle))
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["PageNotFound"];
                return result;
            }

            var title = pageTitle.Trim();
            var page = await _queryRepository.Table<Page>()
                .Include(x => x.Writer)
                .Include(x => x.Editor)
                .Include(x => x.PageTags)
                .ThenInclude(x => x.Tag)
                .Where(x => x.PageTitle == title)
                .FirstOrDefaultAsync();

            if (page == null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["PageNotFound"];
                return result;
            }

            result.Data = MapToModel(page);
            return result;
        }

        public async Task<Result<List<PageSitemapItemModel>>> GetPagesForSitemap()
        {
            var result = new Result<List<PageSitemapItemModel>>();
            result.Data = await _queryRepository.Table<Page>()
                .AsNoTracking()
                .Where(x => x.PageTitle != null && x.PageTitle != "")
                .OrderBy(x => x.Id)
                .Select(x => new PageSitemapItemModel
                {
                    Id = x.Id,
                    PageTitle = x.PageTitle,
                    EditDate = x.EditDate,
                    RegisterDate = x.RegisterDate,
                })
                .ToListAsync();
            return result;
        }

        private static PageModel MapToModel(Page page)
        {
            return new PageModel()
            {
                Id = page.Id,
                PageTitle = page.PageTitle,
                Subject = page.Subject,
                Body = page.Body,
                RegisterDate = page.RegisterDate,
                EditDate = page.EditDate,
                WriterId = page.WriterId,
                EditorId = page.EditorId,
                Writer = new AuthorModel()
                {
                    Id = page.Writer.Id,
                    Name = page.Writer.Name,
                    UserName = page.Writer.UserName,
                    Avatar = page.Writer.Avatar
                },
                Editor = new AuthorModel()
                {
                    Id = page.Editor?.Id ?? 0,
                    Name = page.Editor?.Name,
                    UserName = page.Editor?.UserName,
                    Avatar = page.Editor?.Avatar
                },
                Tags = page.PageTags?
                    .Where(x => x.Tag != null)
                    .Select(x => x.Tag.Title)
                    .ToList() ?? new List<string>(),
            };
        }

        private static string[] NormalizeTags(IEnumerable<string>? tags)
        {
            return (tags ?? Enumerable.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="pageModel"></param>
        /// <returns></returns>
        public async Task<Result<PageModel>> Add(PageModel pageModel)
        {
            var result = new Result<PageModel>();
            try
            {
                bool isExist = await _queryRepository.Table<Page>().AnyAsync(x => x.PageTitle == pageModel.PageTitle);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["SubjectAlreadyExists"];
                    result.Errors.Add(new Error(nameof(pageModel.Subject), _sharedlocalizer["SubjectAlreadyExists"]));
                    return result;
                }

                var tags = NormalizeTags(pageModel.Tags);
                pageModel.Tags = tags.ToList();
                await _tagService.Add(tags);

                var page = new Page()
                {
                    PageTitle = pageModel.PageTitle,
                    Subject = pageModel.Subject,
                    Body = pageModel.Body,
                    RegisterDate = DateTime.UtcNow,
                    WriterId = pageModel.WriterId,
                };

                await _commandRepository.InsertAsync(page);
                await _commandRepository.SaveChangesAsync();

                var newTagIds = (await _tagService.GetListByTitle(tags)).Data?.Select(x => x.Id).ToArray() ?? Array.Empty<int>();
                await UpdatePageTags(page.Id, newTagIds);

                pageModel.Id = page.Id;
                result.Data = pageModel;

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
        /// <param name="pageModel"></param>
        /// <returns></returns>
        public async Task<Result<PageModel>> Update(PageModel pageModel)
        {
            var result = new Result<PageModel>();
            try
            {
                var page = await _queryRepository.Table<Page>().AsNoTracking().FirstAsync(x => x.Id == pageModel.Id);
                if (page is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["PageNotFound"];
                    return result;
                }
                bool isExist = await _queryRepository.Table<Page>().AnyAsync(x => x.Id != pageModel.Id && x.PageTitle == pageModel.PageTitle);
                if (isExist)
                {
                    result.Status = ResultStatusEnum.ItsDuplicate;
                    result.Message = _sharedlocalizer["SubjectAlreadyExists"];
                    result.Errors.Add(new Error(nameof(pageModel.Subject), _sharedlocalizer["SubjectAlreadyExists"]));
                    return result;
                }

                var tags = NormalizeTags(pageModel.Tags);
                pageModel.Tags = tags.ToList();
                await _tagService.Add(tags);

                page.PageTitle = pageModel.PageTitle;
                page.Subject = pageModel.Subject;
                page.Body = pageModel.Body;
                page.EditorId = pageModel.EditorId;
                page.EditDate = DateTime.UtcNow;

                // Disconnect graph collections — Update() with empty Tags/PageTags would delete joins
                page.Tags = null!;
                page.PageTags = null!;

                _commandRepository.Update(page);
                await _commandRepository.SaveChangesAsync();

                var newTagIds = (await _tagService.GetListByTitle(tags)).Data?.Select(x => x.Id).ToArray() ?? Array.Empty<int>();
                await UpdatePageTags(page.Id, newTagIds);

                result.Data = pageModel;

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
        public async Task<Result> UpdatePageTags(int pageId, int[] newTags)
        {
            var result = new Result();
            try
            {
                newTags ??= Array.Empty<int>();
                var pageTags = await _queryRepository.Table<PageTag>().Where(x => x.PageId == pageId).ToListAsync();
                var currentTags = pageTags.Select(x => x.TagId).OrderBy(x => x).ToArray();
                var desiredTags = newTags.Distinct().OrderBy(x => x).ToArray();

                if (!desiredTags.SequenceEqual(currentTags))
                {
                    foreach (var pageTag in pageTags)
                    {
                        _commandRepository.Delete(pageTag);
                    }
                    foreach (var tagId in desiredTags)
                    {
                        await _commandRepository.InsertAsync(new PageTag()
                        {
                            PageId = pageId,
                            TagId = tagId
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
        public async Task<Result> Delete(int id)
        {
            var result = new Result();
            var page = await _queryRepository.Table<Page>().FirstOrDefaultAsync(x => x.Id == id);
            if (page is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["PageNotFound"];
                return result;
            }

            _commandRepository.Delete(page);

            await _commandRepository.SaveChangesAsync();

            return result;
        }

    }
}