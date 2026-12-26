using Hydra.Auth.Constants;
using Hydra.Auth.Domain;
using Hydra.Auth.Interface;
using Hydra.Cms.Core.Constants;
using Hydra.Cms.Core.Domain;
using Hydra.Ecommerce.Core.Constants;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Search.Api.Interfaces;
using Hydra.Search.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Hydra.Search.Api.Services
{
    public class GlobalSearchService : IGlobalSearchService
    {
        private const int MinQueryLength = 2;
        private const int DefaultTake = 5;
        private const int MaxTake = 10;
        private const string LikeEscape = @"\";

        private readonly IQueryRepository _queryRepository;
        private readonly IPermissionChecker _permissionChecker;

        public GlobalSearchService(IQueryRepository queryRepository, IPermissionChecker permissionChecker)
        {
            _queryRepository = queryRepository;
            _permissionChecker = permissionChecker;
        }

        public async Task<Result<GlobalSearchResponse>> SearchAsync(int userId, string query, int takePerType)
        {
            var result = new Result<GlobalSearchResponse>
            {
                Data = new GlobalSearchResponse()
            };

            var term = (query ?? string.Empty).Trim();
            if (term.Length < MinQueryLength)
            {
                return result;
            }

            var take = Math.Clamp(takePerType <= 0 ? DefaultTake : takePerType, 1, MaxTake);
            var pattern = $"%{EscapeLikePattern(term)}%";
            var sections = new List<SearchSectionDto>();

            // Sequential: shared DbContext is not thread-safe.
            if (_permissionChecker.IsAuthorized(userId, EcommercePermissionTypes.SALE_PRODUCT_MANAGEMENT))
            {
                var section = await SearchProductsAsync(pattern, take);
                if (section.Hits.Count > 0) sections.Add(section);
            }

            if (_permissionChecker.IsAuthorized(userId, EcommercePermissionTypes.SALE_ORDER_MANAGEMENT))
            {
                var section = await SearchOrdersAsync(term, pattern, take);
                if (section.Hits.Count > 0) sections.Add(section);
            }

            if (_permissionChecker.IsAuthorized(userId, EcommercePermissionTypes.SALE_ADDRESS_MANAGEMENT))
            {
                var section = await SearchAddressesAsync(pattern, take);
                if (section.Hits.Count > 0) sections.Add(section);
            }

            if (_permissionChecker.IsAuthorized(userId, CmsPermissionTypes.CMS_ARTICLE_MANAGEMENT))
            {
                var section = await SearchArticlesAsync(pattern, take);
                if (section.Hits.Count > 0) sections.Add(section);
            }

            if (_permissionChecker.IsAuthorized(userId, CmsPermissionTypes.CMS_LINK_MANAGEMENT))
            {
                var section = await SearchLinksAsync(pattern, take);
                if (section.Hits.Count > 0) sections.Add(section);
            }

            if (_permissionChecker.IsAuthorized(userId, CmsPermissionTypes.CMS_MENU_MANAGEMENT))
            {
                var section = await SearchMenusAsync(pattern, take);
                if (section.Hits.Count > 0) sections.Add(section);
            }

            if (_permissionChecker.IsAuthorized(userId, AuthPermissionTypes.AUTH_USER_MANAGEMENT))
            {
                var section = await SearchUsersAsync(pattern, take);
                if (section.Hits.Count > 0) sections.Add(section);
            }

            result.Data.Sections = sections;
            return result;
        }

        private async Task<SearchSectionDto> SearchProductsAsync(string pattern, int take)
        {
            var hits = await _queryRepository.Table<Product>()
                .AsNoTracking()
                .Where(x => !x.Deleted &&
                    (EF.Functions.ILike(x.Name, pattern, LikeEscape) ||
                     EF.Functions.ILike(x.SKU, pattern, LikeEscape)))
                .OrderBy(x => x.Name)
                .Take(take)
                .Select(x => new SearchHitDto
                {
                    Id = x.Id.ToString(),
                    Title = x.Name,
                    Subtitle = x.SKU,
                    Href = $"/dashboard/product/edit/{x.Id}"
                })
                .ToListAsync();

            return new SearchSectionDto { Type = "products", Title = "Products", Hits = hits };
        }

        private async Task<SearchSectionDto> SearchOrdersAsync(string term, string pattern, int take)
        {
            var query = _queryRepository.Table<Order>()
                .AsNoTracking()
                .Where(x => !x.Deleted);

            if (int.TryParse(term, out var orderId))
            {
                query = query.Where(x =>
                    x.Id == orderId ||
                    (x.AddressSnapshot != null && EF.Functions.ILike(x.AddressSnapshot, pattern, LikeEscape)) ||
                    (x.RecipientName != null && EF.Functions.ILike(x.RecipientName, pattern, LikeEscape)) ||
                    (x.RecipientEmail != null && EF.Functions.ILike(x.RecipientEmail, pattern, LikeEscape)) ||
                    (x.RecipientPhone != null && EF.Functions.ILike(x.RecipientPhone, pattern, LikeEscape)) ||
                    (x.User != null && (
                        (x.User.Name != null && EF.Functions.ILike(x.User.Name, pattern, LikeEscape)) ||
                        (x.User.UserName != null && EF.Functions.ILike(x.User.UserName, pattern, LikeEscape)) ||
                        (x.User.Email != null && EF.Functions.ILike(x.User.Email, pattern, LikeEscape)))) ||
                    (x.Payment != null && (
                        (x.Payment.TransactionTrackingCode != null && EF.Functions.ILike(x.Payment.TransactionTrackingCode, pattern, LikeEscape)) ||
                        (x.Payment.PaymentTrackingCode != null && EF.Functions.ILike(x.Payment.PaymentTrackingCode, pattern, LikeEscape)))) ||
                    x.Shipments.Any(s => s.TrackingNumber != null && EF.Functions.ILike(s.TrackingNumber, pattern, LikeEscape)));
            }
            else
            {
                query = query.Where(x =>
                    (x.AddressSnapshot != null && EF.Functions.ILike(x.AddressSnapshot, pattern, LikeEscape)) ||
                    (x.RecipientName != null && EF.Functions.ILike(x.RecipientName, pattern, LikeEscape)) ||
                    (x.RecipientEmail != null && EF.Functions.ILike(x.RecipientEmail, pattern, LikeEscape)) ||
                    (x.RecipientPhone != null && EF.Functions.ILike(x.RecipientPhone, pattern, LikeEscape)) ||
                    (x.User != null && (
                        (x.User.Name != null && EF.Functions.ILike(x.User.Name, pattern, LikeEscape)) ||
                        (x.User.UserName != null && EF.Functions.ILike(x.User.UserName, pattern, LikeEscape)) ||
                        (x.User.Email != null && EF.Functions.ILike(x.User.Email, pattern, LikeEscape)))) ||
                    (x.Payment != null && (
                        (x.Payment.TransactionTrackingCode != null && EF.Functions.ILike(x.Payment.TransactionTrackingCode, pattern, LikeEscape)) ||
                        (x.Payment.PaymentTrackingCode != null && EF.Functions.ILike(x.Payment.PaymentTrackingCode, pattern, LikeEscape)))) ||
                    x.Shipments.Any(s => s.TrackingNumber != null && EF.Functions.ILike(s.TrackingNumber, pattern, LikeEscape)));
            }

            var hits = await query
                .OrderByDescending(x => x.CreatedOnUtc)
                .Take(take)
                .Select(x => new SearchHitDto
                {
                    Id = x.Id.ToString(),
                    Title = $"Order #{x.Id}",
                    Subtitle = x.User != null
                        ? (x.User.Name ?? x.User.UserName ?? x.RecipientName)
                        : x.RecipientName,
                    Href = $"/dashboard/order/{x.Id}"
                })
                .ToListAsync();

            return new SearchSectionDto { Type = "orders", Title = "Orders", Hits = hits };
        }

        private async Task<SearchSectionDto> SearchAddressesAsync(string pattern, int take)
        {
            var hits = await _queryRepository.Table<Address>()
                .AsNoTracking()
                .Where(x =>
                    EF.Functions.ILike(x.Title, pattern, LikeEscape) ||
                    EF.Functions.ILike(x.City, pattern, LikeEscape) ||
                    EF.Functions.ILike(x.Address1, pattern, LikeEscape) ||
                    EF.Functions.ILike(x.PhoneNumber, pattern, LikeEscape) ||
                    (x.ZipPostalCode != null && EF.Functions.ILike(x.ZipPostalCode, pattern, LikeEscape)))
                .OrderByDescending(x => x.CreatedOnUtc)
                .Take(take)
                .Select(x => new SearchHitDto
                {
                    Id = x.Id.ToString(),
                    Title = string.IsNullOrEmpty(x.Title) ? x.Address1 : x.Title,
                    Subtitle = $"{x.City} — {x.Address1}",
                    Href = $"/dashboard/user/edit/{x.UserId}"
                })
                .ToListAsync();

            return new SearchSectionDto { Type = "addresses", Title = "Addresses", Hits = hits };
        }

        private async Task<SearchSectionDto> SearchArticlesAsync(string pattern, int take)
        {
            var hits = await _queryRepository.Table<Article>()
                .AsNoTracking()
                .Where(x => !x.IsDeleted && EF.Functions.ILike(x.Subject, pattern, LikeEscape))
                .OrderByDescending(x => x.PublishDate)
                .Take(take)
                .Select(x => new SearchHitDto
                {
                    Id = x.Id.ToString(),
                    Title = x.Subject,
                    Subtitle = x.IsDraft ? "Draft" : "Published",
                    Href = $"/dashboard/article/edit/{x.Id}"
                })
                .ToListAsync();

            return new SearchSectionDto { Type = "articles", Title = "Articles", Hits = hits };
        }

        private async Task<SearchSectionDto> SearchLinksAsync(string pattern, int take)
        {
            var hits = await _queryRepository.Table<Link>()
                .AsNoTracking()
                .Where(x =>
                    EF.Functions.ILike(x.Title, pattern, LikeEscape) ||
                    EF.Functions.ILike(x.Url, pattern, LikeEscape))
                .OrderBy(x => x.Order)
                .Take(take)
                .Select(x => new SearchHitDto
                {
                    Id = x.Id.ToString(),
                    Title = x.Title,
                    Subtitle = x.Url,
                    Href = "/dashboard/link/list"
                })
                .ToListAsync();

            return new SearchSectionDto { Type = "links", Title = "Links", Hits = hits };
        }

        private async Task<SearchSectionDto> SearchMenusAsync(string pattern, int take)
        {
            var hits = await _queryRepository.Table<Menu>()
                .AsNoTracking()
                .Where(x =>
                    EF.Functions.ILike(x.Title, pattern, LikeEscape) ||
                    EF.Functions.ILike(x.Url, pattern, LikeEscape))
                .OrderBy(x => x.Order)
                .Take(take)
                .Select(x => new SearchHitDto
                {
                    Id = x.Id.ToString(),
                    Title = x.Title,
                    Subtitle = x.Url,
                    Href = "/dashboard/menu/list"
                })
                .ToListAsync();

            return new SearchSectionDto { Type = "menus", Title = "Menus", Hits = hits };
        }

        private async Task<SearchSectionDto> SearchUsersAsync(string pattern, int take)
        {
            var hits = await _queryRepository.Table<User>()
                .AsNoTracking()
                .Where(x =>
                    (x.Name != null && EF.Functions.ILike(x.Name, pattern, LikeEscape)) ||
                    (x.UserName != null && EF.Functions.ILike(x.UserName, pattern, LikeEscape)) ||
                    (x.Email != null && EF.Functions.ILike(x.Email, pattern, LikeEscape)) ||
                    (x.PhoneNumber != null && EF.Functions.ILike(x.PhoneNumber, pattern, LikeEscape)))
                .OrderBy(x => x.UserName)
                .Take(take)
                .Select(x => new SearchHitDto
                {
                    Id = x.Id.ToString(),
                    Title = x.Name ?? x.UserName ?? x.Email ?? x.Id.ToString(),
                    Subtitle = x.Email ?? x.UserName,
                    Href = $"/dashboard/user/edit/{x.Id}"
                })
                .ToListAsync();

            return new SearchSectionDto { Type = "users", Title = "Users", Hits = hits };
        }

        private static string EscapeLikePattern(string value)
        {
            return value
                .Replace(@"\", @"\\", StringComparison.Ordinal)
                .Replace("%", @"\%", StringComparison.Ordinal)
                .Replace("_", @"\_", StringComparison.Ordinal);
        }
    }
}
