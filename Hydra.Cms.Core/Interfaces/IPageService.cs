using Hydra.Cms.Core.Models;
using Hydra.Kernel.GeneralModels;


namespace Hydra.Cms.Core.Interfaces
{
    public interface IPageService
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="dataGrid"></param>
        /// <returns></returns>
        Task<Result<PaginatedList<PageModel>>> GetList(GridDataBound dataGrid);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        Task<Result<PageModel>> GetById(int id);

        /// <summary>
        /// Public lookup by page title (URL slug).
        /// </summary>
        Task<Result<PageModel>> GetByPageTitle(string pageTitle);

        /// <summary>
        /// Returns CMS page titles and dates for storefront sitemap generation.
        /// </summary>
        Task<Result<List<PageSitemapItemModel>>> GetPagesForSitemap();

        /// <summary>
        /// 
        /// </summary>
        /// <param name="pageModel"></param>
        /// <returns></returns>
        Task<Result<PageModel>> Add(PageModel pageModel);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="pageModel"></param>
        /// <returns></returns>
        Task<Result<PageModel>> Update(PageModel pageModel);


        /// <summary>
        /// 
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        Task<Result> Delete(int id);


    }
}
