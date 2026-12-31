using Hydra.Kernel.Setting.Interface;
using EFCoreSecondLevelCacheInterceptor;
using Hydra.Common.Core.Interfaces;
using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Hydra.Kernel;
using Hydra.Kernel.GeneralModels;
using Hydra.Kernel.Interface;
using Hydra.Product.Core.Interfaces;
using Hydra.Product.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Globalization;

using Microsoft.Extensions.Localization;
using Hydra.Kernel.Resources;
namespace Hydra.Product.Api.Services
{
    public class ProductService : IProductService
    {
        private readonly IQueryRepository _queryRepository;
        private readonly ICommandRepository _commandRepository;
        private readonly IStringLocalizer<SharedResource> _sharedlocalizer;
        private readonly IServiceScopeFactory? _serviceScopeFactory;

        private readonly string _groupingKey;

        private readonly IShopSettingService _shop;

        public ProductService(
            IShopSettingService shop,
            Hydra.Ecommerce.Core.CatalogGrouping grouping,
            IQueryRepository queryRepository,
            ICommandRepository commandRepository,
            IStringLocalizer<SharedResource> sharedlocalizer,
            IServiceScopeFactory? serviceScopeFactory = null)
        {
            _groupingKey = grouping.Key;
            _sharedlocalizer = sharedlocalizer;
            _shop = shop;
            _queryRepository = queryRepository;
            _commandRepository = commandRepository;
            _serviceScopeFactory = serviceScopeFactory;
        }

        /// <summary>
        /// Lean published-product query used for filtering/search (no Includes).
        /// </summary>
        private IQueryable<Ecommerce.Core.Domain.Product> GetPublishedFilterQuery()
        {
            var currentDateTime = DateTime.UtcNow;
            return _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                .Where(x => x.Deleted == false && x.Published == true &&
                            x.AvailableStartDateTimeUtc <= currentDateTime &&
                            (x.AvailableEndDateTimeUtc == null || x.AvailableEndDateTimeUtc >= currentDateTime));
        }

        /// <summary>
        /// Projects products to storefront display models without Includes (EF translates navigations).
        /// </summary>
        private static IQueryable<ProductDisplayModel> ProjectToProductDisplayModels(IQueryable<Ecommerce.Core.Domain.Product> query)
        {
            return (from product in query
                    select new ProductDisplayModel()
                    {
                        Id = product.Id,
                        Name = product.Name,
                        SKU = product.SKU,
                        Slug = product.Slug,
                        CreateUserId = product.CreateUserId,
                        UpdateUserId = product.UpdateUserId,
                        MetaKeywords = product.MetaKeywords,
                        MetaTitle = product.MetaTitle,
                        FullDescription = product.FullDescription,
                        ShortDescription = product.ShortDescription,
                        AdminComment = product.AdminComment,
                        MetaDescription = product.MetaDescription,
                        DeliveryDateType = product.DeliveryDateType,
                        TaxCategoryId = product.TaxCategoryId,
                        TaxCategoryName = product.TaxCategory.Name,
                        StockQuantity = product.ProductVariants.Sum(v => v.ProductInventory != null ? v.ProductInventory.StockQuantity - v.ProductInventory.ReservedQuantity : 0),
                        MinStockQuantity = product.MinStockQuantity,
                        OrderMinimumQuantity = product.OrderMinimumQuantity,
                        OrderMaximumQuantity = product.OrderMaximumQuantity,
                        CurrencyType = product.CurrencyType,
                        MeasureType = product.MeasureType,
                        DisplayOrder = product.DisplayOrder,
                        ApprovedRatingSum = product.ApprovedRatingSum,
                        ApprovedTotalReviews = product.ApprovedTotalReviews,
                        HasDiscountsApplied = product.HasDiscountsApplied,
                        MarkAsNew = product.MarkAsNew,
                        MarkAsNewStartDateTimeUtc = product.MarkAsNewStartDateTimeUtc,
                        MarkAsNewEndDateTimeUtc = product.MarkAsNewEndDateTimeUtc,
                        NotReturnable = product.NotReturnable,
                        AllowedQuantities = product.AllowedQuantities,
                        IsTaxExempt = product.IsTaxExempt,
                        ShowOnHomepage = product.ShowOnHomepage,
                        IsFreeShipping = product.IsFreeShipping,
                        AllowCustomerReviews = product.AllowCustomerReviews,
                        DisplayStockQuantity = product.DisplayStockQuantity,
                        DisableBuyButton = product.DisableBuyButton,
                        DisableWishlistButton = product.DisableWishlistButton,
                        AvailableForPreOrder = product.AvailableForPreOrder,
                        CallForPrice = product.CallForPrice,
                        CreatedOnUtc = product.CreatedOnUtc,
                        UpdatedOnUtc = product.UpdatedOnUtc,
                        ImagePreview = new FileStorage.Core.Models.FileUploadModel(product.ImagePreview),
                        ImagePaths = product.ProductImages.Select(x => x.Image.FullPath).ToList(),
                        Categories = product.ProductCategories.Select(cat => new CategoryDisplayModel(cat.Category)).ToList(),
                        Manufacturers = product.ProductManufacturers.Select(c => new ManufacturerDisplayModel(c.Manufacturer)).ToList(),
                        Attributes = product.ProductAttributes.Select(c => c.Attribute).Select(attribute => new ProductAttributeDisplayModel(attribute)).ToList(),
                        ProductTags = product.ProductProductTags.Select(x => x.ProductTag).Select(cat => cat.Name).ToList(),
                        Variants = product.ProductVariants.Select(v => new ProductVariantDisplayModel()
                        {
                            // Keep currency on each projected variant when clients cache it separately from its product.
                            CurrencyType = v.Product.CurrencyType,
                            Id = v.Id,
                            SKU = v.SKU,
                            ProductId = v.ProductId,
                            SellPrice = v.SellPrice,
                            OldSellPrice = v.OldSellPrice,
                            ProductInventory = v.ProductInventory != null ? new ProductInventoryDisplayModel()
                            {
                                Id = v.ProductInventory.Id,
                                VariantId = v.ProductInventory.VariantId,
                                StockQuantity = v.ProductInventory.StockQuantity,
                                ReservedQuantity = v.ProductInventory.ReservedQuantity
                            } : null,
                            ProductAttributes = v.VariantAttributes.Select(va => new ProductAttributeDisplayModel()
                            {
                                Id = va.Attribute.Id,
                                AttributeType = va.Attribute.AttributeType,
                                Description = va.Attribute.Description,
                                DisplayOrder = va.Attribute.DisplayOrder,
                                DisplayName = va.Attribute.DisplayName,
                                ImagePreview = new FileStorage.Core.Models.FileUploadModel(va.Attribute.ImagePreview),
                                Key = va.Attribute.Key,
                            }).ToList(),
                        }).ToList(),
                    }).AsNoTracking();
        }

        /// <summary>
        /// Published products with related data loaded (detail / curated views).
        /// </summary>
        public IQueryable<Ecommerce.Core.Domain.Product> GetPublishedQuery()
        {
            return GetPublishedFilterQuery()
                            .Include(x => x.ProductVariants).ThenInclude(v => v.ProductInventory)
                            .Include(x => x.ProductVariants).ThenInclude(v => v.VariantAttributes).ThenInclude(va => va.Attribute).ThenInclude(a => a.ImagePreview)
                            .Include(x => x.ProductCategories).ThenInclude(x => x.Category).ThenInclude(x => x.ImagePreview)
                            .Include(x => x.ProductManufacturers).ThenInclude(x => x.Manufacturer).ThenInclude(x => x.ImagePreview)
                            .Include(x => x.ProductProductTags).ThenInclude(x => x.ProductTag)
                            .Include(x => x.ProductAttributes).ThenInclude(x => x.Attribute).ThenInclude(x => x.ImagePreview)
                            .Include(x => x.ProductImages).ThenInclude(x => x.Image)
                            .Include(x => x.ImagePreview)
                            .Include(x => x.TaxCategory);
        }

        public async Task<Result<PaginatedList<ProductDisplayModel>>> GetPublishedProducts(ProductFilterDisplayModel productFilter)
        {
            var result = new Result<PaginatedList<ProductDisplayModel>>();
            var currentDateTime = DateTime.UtcNow;
            // Filter/search without Includes — projection below loads only needed relations
            var query = GetPublishedFilterQuery();

            var maxRange = await query.SelectMany(x => x.ProductVariants).Select(v => (decimal?)v.SellPrice).MaxAsync() ?? 0;

            query = ApplyProductSearch(query, productFilter.SearchInput);

            if (productFilter.HasStockQuantity.HasValue)
            {
                if (productFilter.HasStockQuantity.Value == true)
                {
                    query = query.Where(x => x.ProductVariants.Sum(v => v.ProductInventory.StockQuantity - v.ProductInventory.ReservedQuantity) > 0);
                }
                else
                {
                    query = query.Where(x => x.ProductVariants.Sum(v => v.ProductInventory.StockQuantity - v.ProductInventory.ReservedQuantity) <= 0);
                }
            }

            if (productFilter.CategoryIds != null && productFilter.CategoryIds.Count > 0)
                query = query.Where(x => x.ProductCategories.Any(c => productFilter.CategoryIds.Contains(c.CategoryId)));

            if (productFilter.ManufacturerIds != null && productFilter.ManufacturerIds.Count > 0)
                query = query.Where(x => x.ProductManufacturers.Any(m => productFilter.ManufacturerIds.Contains(m.ManufacturerId)));

            if (productFilter.ProductTagIds != null && productFilter.ProductTagIds.Count > 0)
                query = query.Where(x => x.ProductProductTags.Any(c => productFilter.ProductTagIds.Contains(c.ProductTagId)));

            if (productFilter.AttributeTypes != null && productFilter.AttributeTypes.Count > 0)
                query = query.Where(x => x.ProductAttributes.Any(c => productFilter.AttributeTypes.Contains(c.Attribute.AttributeType))
                    || x.ProductVariants.Any(v => v.VariantAttributes.Any(a => productFilter.AttributeTypes.Contains(a.Attribute.AttributeType))));

            if (productFilter.AttributeKeys != null && productFilter.AttributeKeys.Count > 0)
            {
                var attributeKeys = productFilter.AttributeKeys
                    .Where(k => !string.IsNullOrWhiteSpace(k))
                    .Select(k => k.Trim())
                    .Distinct()
                    .ToList();

                if (attributeKeys.Count > 0)
                {
                    var filterable = _queryRepository.Table<ProductAttributeType>()
                        .Where(t => t.IsEnabled && t.Filterable).Select(t => t.Id);
                    var selected = await _queryRepository.Table<ProductAttribute>()
                        .Where(a => attributeKeys.Contains(a.Key) && filterable.Contains(a.AttributeType))
                        .Select(a => new { a.Key, a.AttributeType })
                        .ToListAsync();

                    if (selected.Count != attributeKeys.Count)
                        query = query.Where(_ => false);
                    else
                    {
                        // Each group may match a shared product value or a value on the SAME SKU.
                        // Products with no variants can still match shared attributes.
                        var variants = _queryRepository.Table<ProductVariant>();
                        var simple = query.Where(p => !p.ProductVariants.Any());
                        foreach (var group in selected.GroupBy(a => a.AttributeType))
                        {
                            var keys = group.Select(a => a.Key).ToArray();
                            simple = simple.Where(p => p.ProductAttributes.Any(a => keys.Contains(a.Attribute.Key)));
                            variants = variants.Where(v =>
                                v.Product.ProductAttributes.Any(a => keys.Contains(a.Attribute.Key)) ||
                                v.VariantAttributes.Any(a => keys.Contains(a.Attribute.Key)));
                        }
                        var ids = simple.Select(p => p.Id);
                        query = query.Where(p => ids.Contains(p.Id) || variants.Any(v => v.ProductId == p.Id));
                    }
                }
            }

            if (productFilter.DateFilter.HasValue)
            {
                switch (productFilter.DateFilter)
                {
                    case DateFilter.Today:
                        query = query.Where(x => x.AvailableStartDateTimeUtc.Date == currentDateTime.Date);
                        break;
                    case DateFilter.ThisWeek:
                        var startOfWeek = currentDateTime.AddDays(-(int)currentDateTime.DayOfWeek);
                        query = query.Where(x => x.AvailableStartDateTimeUtc.Date >= startOfWeek);
                        break;
                    case DateFilter.ThisMonth:
                        query = query.Where(x => x.AvailableStartDateTimeUtc.Month == currentDateTime.Month && x.AvailableStartDateTimeUtc.Year == currentDateTime.Year);
                        break;
                    case DateFilter.Last3Months:
                        var threeMonthsAgo = currentDateTime.AddMonths(-3);
                        query = query.Where(x => x.AvailableStartDateTimeUtc >= threeMonthsAgo);
                        break;
                    case DateFilter.Last6Months:
                        var sixMonthsAgo = currentDateTime.AddMonths(-6);
                        query = query.Where(x => x.AvailableStartDateTimeUtc >= sixMonthsAgo);
                        break;
                    case DateFilter.ThisYear:
                        query = query.Where(x => x.AvailableStartDateTimeUtc.Year == currentDateTime.Year);
                        break;
                }
            }

            if (productFilter.HasDiscounts.HasValue && productFilter.HasDiscounts == true)
                query = query.Where(x => x.ProductVariants.Any(v => v.SellPrice < v.OldSellPrice && v.OldSellPrice > 0));

            if (productFilter.FromSellUnitPrice.HasValue)
                query = query.Where(x => x.ProductVariants.Any(v => v.SellPrice >= productFilter.FromSellUnitPrice.Value));

            if (productFilter.ToSellUnitPrice.HasValue)
                query = query.Where(x => x.ProductVariants.Any(v => v.SellPrice <= productFilter.ToSellUnitPrice.Value));

            if (productFilter.Sorting != null)
            {
                switch (productFilter.Sorting)
                {
                    case Kernel.Enums.SortingType.SortNewest:
                        query = query.OrderBy(x => x.AvailableStartDateTimeUtc); break;
                    case Kernel.Enums.SortingType.SortOldest:
                        query = query.OrderByDescending(x => x.AvailableStartDateTimeUtc); break;
                    case Kernel.Enums.SortingType.SortPopular:
                        query = query.OrderByDescending(x => x.ApprovedTotalReviews); break;
                    case Kernel.Enums.SortingType.SortRating:
                        query = query.OrderByDescending(x => x.ApprovedRatingSum); break;
                    case Kernel.Enums.SortingType.SortNameAsc:
                        query = query.OrderBy(x => x.Name); break;
                    case Kernel.Enums.SortingType.SortNameDesc:
                        query = query.OrderByDescending(x => x.Name); break;
                    case Kernel.Enums.SortingType.SortPriceAsc:
                        query = query.OrderBy(x => x.ProductVariants.Min(v => v.SellPrice)); break;
                    case Kernel.Enums.SortingType.SortPriceDesc:
                        query = query.OrderByDescending(x => x.ProductVariants.Max(v => v.SellPrice)); break;
                    default:
                        query = query.OrderBy(x => x.AvailableStartDateTimeUtc); break;
                }
            }

            var list = ProjectToProductDisplayModels(query).Cacheable();

            result.Data = await list.ToPaginatedListAsync(productFilter.PageIndex, productFilter.PageSize);
            result.Data.MaxRange = maxRange;

            // Non-blocking search term recording on initial search page
            if (_serviceScopeFactory != null &&
                !string.IsNullOrWhiteSpace(productFilter.SearchInput) &&
                productFilter.PageIndex <= 1)
            {
                var searchKeyword = productFilter.SearchInput.Trim();
                var resultCount = result.Data.TotalItems;
                _ = Task.Run(async () =>
                {
                    try
                    {
                        using var scope = _serviceScopeFactory.CreateScope();
                        var searchTermService = scope.ServiceProvider.GetService<ISearchTermService>();
                        if (searchTermService != null)
                        {
                           await searchTermService.RecordSearchAsync(searchKeyword, resultCount);
                        }
                    }
                    catch
                    {
                        // Fire-and-forget: ignore background recording errors
                    }
                });
            }

            return result;
        }

        public async Task<Result<List<CuratedStyleProductModel>>> GetPublishedCuratedStyleProducts()
        {
            var result = new Result<List<CuratedStyleProductModel>>();
            var currentDateTime = DateTime.UtcNow;

            var groupingId = await _queryRepository.Table<ProductAttributeType>()
                .Where(type => type.Key == _groupingKey).Select(type => (int?)type.Id).SingleOrDefaultAsync();
            var products = await GetPublishedQuery().Where(x => x.ProductAttributes.Any(a =>
                        a.Attribute.AttributeType == groupingId))
                .AsNoTracking().ToListAsync();

            var groups = products
                .SelectMany(p => p.ProductAttributes
                    .Where(a => a.Attribute.AttributeType == groupingId)
                    .Select(a => new { a.Attribute.Id, a.Attribute, Product = p }))
                .GroupBy(x => x.Id)
                .Select(g => new CuratedStyleProductModel
                {
                    AttributeId = g.Key,
                    AttributeName = g.First().Attribute.DisplayName,
                    AttributeKey = g.First().Attribute.Key,
                    AttributeValue = g.First().Attribute.Key,
                    AttributeDescription = g.First().Attribute.Description,
                    ImagePreview = new FileStorage.Core.Models.FileUploadModel(g.First().Attribute.ImagePreview),
                    Products = g.Select(x => new ProductDisplayModel
                    {
                        Id = x.Product.Id,
                        Name = x.Product.Name,
                        SKU = x.Product.SKU,
                        Slug = x.Product.Slug,
                        CreateUserId = x.Product.CreateUserId,
                        UpdateUserId = x.Product.UpdateUserId,
                        MetaKeywords = x.Product.MetaKeywords,
                        MetaTitle = x.Product.MetaTitle,
                        FullDescription = x.Product.FullDescription,
                        ShortDescription = x.Product.ShortDescription,
                        AdminComment = x.Product.AdminComment,
                        MetaDescription = x.Product.MetaDescription,
                        DeliveryDateType = x.Product.DeliveryDateType,
                        TaxCategoryId = x.Product.TaxCategoryId,
                        TaxCategoryName = x.Product.TaxCategory?.Name,
                        StockQuantity = x.Product.ProductVariants.Sum(v => v.ProductInventory != null ? v.ProductInventory.StockQuantity - v.ProductInventory.ReservedQuantity : 0),
                        MinStockQuantity = x.Product.MinStockQuantity,
                        OrderMinimumQuantity = x.Product.OrderMinimumQuantity,
                        OrderMaximumQuantity = x.Product.OrderMaximumQuantity,
                        CurrencyType = x.Product.CurrencyType,
                        MeasureType = x.Product.MeasureType,
                        DisplayOrder = x.Product.DisplayOrder,
                        ApprovedRatingSum = x.Product.ApprovedRatingSum,
                        ApprovedTotalReviews = x.Product.ApprovedTotalReviews,
                        HasDiscountsApplied = x.Product.HasDiscountsApplied,
                        MarkAsNew = x.Product.MarkAsNew,
                        MarkAsNewStartDateTimeUtc = x.Product.MarkAsNewStartDateTimeUtc,
                        MarkAsNewEndDateTimeUtc = x.Product.MarkAsNewEndDateTimeUtc,
                        NotReturnable = x.Product.NotReturnable,
                        AllowedQuantities = x.Product.AllowedQuantities,
                        IsTaxExempt = x.Product.IsTaxExempt,
                        ShowOnHomepage = x.Product.ShowOnHomepage,
                        IsFreeShipping = x.Product.IsFreeShipping,
                        AllowCustomerReviews = x.Product.AllowCustomerReviews,
                        DisplayStockQuantity = x.Product.DisplayStockQuantity,
                        DisableBuyButton = x.Product.DisableBuyButton,
                        DisableWishlistButton = x.Product.DisableWishlistButton,
                        AvailableForPreOrder = x.Product.AvailableForPreOrder,
                        CallForPrice = x.Product.CallForPrice,
                        CreatedOnUtc = x.Product.CreatedOnUtc,
                        UpdatedOnUtc = x.Product.UpdatedOnUtc,
                        ImagePreview = new FileStorage.Core.Models.FileUploadModel(x.Product.ImagePreview),
                        ImagePaths = x.Product.ProductImages.Select(pi => pi.Image.FullPath).ToList(),
                        Categories = x.Product.ProductCategories.Select(cat => new CategoryDisplayModel(cat.Category)).ToList(),
                        Manufacturers = x.Product.ProductManufacturers.Select(m => new ManufacturerDisplayModel(m.Manufacturer)).ToList(),
                        Attributes = x.Product.ProductAttributes.Select(c => c.Attribute).Select(attribute => new ProductAttributeDisplayModel(attribute)).ToList(),
                        ProductTags = x.Product.ProductProductTags.Select(x => x.ProductTag).Select(cat => cat.Name).ToList(),
                        Variants = x.Product.ProductVariants.Select(v => new ProductVariantDisplayModel()
                        {
                            CurrencyType = v.Product.CurrencyType,
                            Id = v.Id,
                            SKU = v.SKU,
                            ProductId = v.ProductId,
                            SellPrice = v.SellPrice,
                            OldSellPrice = v.OldSellPrice,
                            ProductInventory = v.ProductInventory != null ? new ProductInventoryDisplayModel()
                            {
                                Id = v.ProductInventory.Id,
                                VariantId = v.ProductInventory.VariantId,
                                StockQuantity = v.ProductInventory.StockQuantity,
                                ReservedQuantity = v.ProductInventory.ReservedQuantity
                            } : null,
                            ProductAttributes = v.VariantAttributes.Select(variant => new ProductAttributeDisplayModel(variant.Attribute)
                    {
                        ImagePreview = new FileStorage.Core.Models.FileUploadModel(variant.Attribute.ImagePreview)
                    }).ToList(),
                        }).ToList()
                    }).Take(4).ToList()
                })
                .ToList();

            result.Data = groups;
            return result;
        }

        public async Task<Result<ProductDisplayModel>> GetPublishedProductById(int id)
        {
            var result = new Result<ProductDisplayModel>();
            var product = await GetPublishedQuery().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);

            if (product is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ProductNotFound"];
                return result;
            }

            var productModel = new ProductDisplayModel()
            {
                Id = product.Id,
                Name = product.Name,
                SKU = product.SKU,
                Slug = product.Slug,
                CreateUserId = product.CreateUserId,
                UpdateUserId = product.UpdateUserId,
                MetaKeywords = product.MetaKeywords,
                MetaTitle = product.MetaTitle,
                FullDescription = product.FullDescription,
                ShortDescription = product.ShortDescription,
                AdminComment = product.AdminComment,
                MetaDescription = product.MetaDescription,
                DeliveryDateType = product.DeliveryDateType,
                TaxCategoryId = product.TaxCategoryId,
                TaxCategoryName = product.TaxCategory.Name,
                StockQuantity = product.ProductVariants.Sum(v => v.ProductInventory != null ? v.ProductInventory.StockQuantity - v.ProductInventory.ReservedQuantity : 0),
                MinStockQuantity = product.MinStockQuantity,
                OrderMinimumQuantity = product.OrderMinimumQuantity,
                OrderMaximumQuantity = product.OrderMaximumQuantity,
                CurrencyType = product.CurrencyType,
                MeasureType = product.MeasureType,
                DisplayOrder = product.DisplayOrder,
                ApprovedRatingSum = product.ApprovedRatingSum,
                ApprovedTotalReviews = product.ApprovedTotalReviews,
                HasDiscountsApplied = product.HasDiscountsApplied,
                MarkAsNew = product.MarkAsNew,
                MarkAsNewStartDateTimeUtc = product.MarkAsNewStartDateTimeUtc,
                MarkAsNewEndDateTimeUtc = product.MarkAsNewEndDateTimeUtc,
                NotReturnable = product.NotReturnable,
                AllowedQuantities = product.AllowedQuantities,
                IsTaxExempt = product.IsTaxExempt,
                ShowOnHomepage = product.ShowOnHomepage,
                IsFreeShipping = product.IsFreeShipping,
                AllowCustomerReviews = product.AllowCustomerReviews,
                DisplayStockQuantity = product.DisplayStockQuantity,
                DisableBuyButton = product.DisableBuyButton,
                DisableWishlistButton = product.DisableWishlistButton,
                AvailableForPreOrder = product.AvailableForPreOrder,
                CallForPrice = product.CallForPrice,
                CreatedOnUtc = product.CreatedOnUtc,
                UpdatedOnUtc = product.UpdatedOnUtc,
                ImagePreview = new FileStorage.Core.Models.FileUploadModel(product.ImagePreview),
                ImagePaths = product.ProductImages.Select(x => x.Image.FullPath).ToList(),
                Categories = product.ProductCategories.Select(cat => new CategoryDisplayModel(cat.Category)).ToList(),
                Manufacturers = product.ProductManufacturers.Select(m => new ManufacturerDisplayModel(m.Manufacturer)).ToList(),
                Attributes = product.ProductAttributes.Select(a => new ProductAttributeDisplayModel(a.Attribute)).ToList(),
                ProductTags = product.ProductProductTags.Select(x => x.ProductTag).Select(cat => cat.Name).ToList(),
                Variants = product.ProductVariants.Select(v => new ProductVariantDisplayModel()
                {
                    CurrencyType = v.Product.CurrencyType,
                    Id = v.Id,
                    SKU = v.SKU,
                    ProductId = v.ProductId,
                    SellPrice = v.SellPrice,
                    OldSellPrice = v.OldSellPrice,
                    ProductInventory = v.ProductInventory != null ? new ProductInventoryDisplayModel()
                    {
                        Id = v.ProductInventory.Id,
                        VariantId = v.ProductInventory.VariantId,
                        StockQuantity = v.ProductInventory.StockQuantity,
                        ReservedQuantity = v.ProductInventory.ReservedQuantity
                    } : null,
                    ProductAttributes = v.VariantAttributes.Select(variant => new ProductAttributeDisplayModel(variant.Attribute)
                    {
                        ImagePreview = new FileStorage.Core.Models.FileUploadModel(variant.Attribute.ImagePreview)
                    }).ToList(),
                }).ToList(),
            };
            result.Data = productModel;
            return result;
        }

        public async Task<Result<ProductDisplayModel>> GetPublishedProductBySlug(string slug)
        {
            var result = new Result<ProductDisplayModel>();
            var normalized = HydraHelper.Slugify(slug);
            if (string.IsNullOrEmpty(normalized))
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ProductNotFound"];
                return result;
            }

            var id = await GetPublishedFilterQuery()
                .Where(x => x.Slug == normalized)
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync();

            if (id is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ProductNotFound"];
                return result;
            }

            return await GetPublishedProductById(id.Value);
        }

        public async Task<Result<List<ProductSitemapItemModel>>> GetPublishedProductsForSitemap()
        {
            var result = new Result<List<ProductSitemapItemModel>>();
            result.Data = await GetPublishedFilterQuery()
                .Where(x => x.Slug != null && x.Slug != "")
                .OrderBy(x => x.Id)
                .Select(x => new ProductSitemapItemModel
                {
                    Id = x.Id,
                    Slug = x.Slug,
                    UpdatedOnUtc = x.UpdatedOnUtc,
                })
                .ToListAsync();
            return result;
        }

        public async Task<Result<List<ProductDisplayModel>>> GetRelatedProducts(int productId, int take = 12)
        {
            var result = new Result<List<ProductDisplayModel>>();
            take = Math.Clamp(take, 1, 24);

            var exists = await GetPublishedFilterQuery().AnyAsync(x => x.Id == productId);
            if (!exists)
            {
                result.Data = [];
                return result;
            }

            // 1) Admin-selected related products (Sale.RelatedProduct)
            var adminRelatedIds = await _queryRepository.Table<RelatedProduct>()
                .AsNoTracking()
                .Where(x => x.ProductId1 == productId)
                .OrderBy(x => x.DisplayOrder)
                .Select(x => x.ProductId2)
                .Take(take)
                .ToListAsync();

            // Keep only published targets
            var publishedAdminIds = adminRelatedIds.Count == 0
                ? []
                : await GetPublishedFilterQuery()
                    .Where(x => adminRelatedIds.Contains(x.Id))
                    .Select(x => x.Id)
                    .ToListAsync();

            var orderedAdminIds = adminRelatedIds.Where(publishedAdminIds.Contains).Distinct().ToList();
            var excludeIds = new HashSet<int>(orderedAdminIds) { productId };
            var selectedIds = new List<int>(orderedAdminIds);

            // 2) Same category / tag suggestions
            if (selectedIds.Count < take)
            {
                var remaining = take - selectedIds.Count;

                var categoryIds = await _queryRepository.Table<ProductCategory>()
                    .AsNoTracking()
                    .Where(x => x.ProductId == productId)
                    .Select(x => x.CategoryId)
                    .ToListAsync();

                var tagIds = await _queryRepository.Table<ProductProductTag>()
                    .AsNoTracking()
                    .Where(x => x.ProductId == productId)
                    .Select(x => x.ProductTagId)
                    .ToListAsync();

                var suggestionQuery = GetPublishedFilterQuery()
                    .Where(x => !excludeIds.Contains(x.Id));

                if (categoryIds.Count > 0 || tagIds.Count > 0)
                {
                    suggestionQuery = suggestionQuery.Where(x =>
                        x.ProductCategories.Any(c => categoryIds.Contains(c.CategoryId)) ||
                        x.ProductProductTags.Any(t => tagIds.Contains(t.ProductTagId)));
                }

                var suggestionIds = await suggestionQuery
                    .OrderByDescending(x => x.ApprovedTotalReviews)
                    .ThenByDescending(x => x.ApprovedRatingSum)
                    .Select(x => x.Id)
                    .Take(remaining)
                    .ToListAsync();

                foreach (var id in suggestionIds)
                {
                    selectedIds.Add(id);
                    excludeIds.Add(id);
                }
            }

            // 3) Popular fillers if still short
            if (selectedIds.Count < take)
            {
                var stillNeed = take - selectedIds.Count;
                var fillerIds = await GetPublishedFilterQuery()
                    .Where(x => !excludeIds.Contains(x.Id))
                    .OrderByDescending(x => x.ApprovedTotalReviews)
                    .ThenByDescending(x => x.ApprovedRatingSum)
                    .Select(x => x.Id)
                    .Take(stillNeed)
                    .ToListAsync();

                selectedIds.AddRange(fillerIds);
            }

            if (selectedIds.Count == 0)
            {
                result.Data = [];
                return result;
            }

            var products = await ProjectToProductDisplayModels(
                    GetPublishedFilterQuery().Where(x => selectedIds.Contains(x.Id)))
                .Cacheable()
                .ToListAsync();

            var orderMap = selectedIds
                .Select((id, index) => (id, index))
                .ToDictionary(x => x.id, x => x.index);

            result.Data = products
                .OrderBy(p => orderMap.GetValueOrDefault(p.Id, int.MaxValue))
                .ToList();

            return result;
        }

        public async Task<Result<PaginatedList<ProductModel>>> GetList(GridDataBound dataGrid)
        {
            return await GetListByDeleted(dataGrid, deleted: false);
        }

        public async Task<Result<PaginatedList<ProductModel>>> GetTrashList(GridDataBound dataGrid)
        {
            return await GetListByDeleted(dataGrid, deleted: true);
        }

        private async Task<Result<PaginatedList<ProductModel>>> GetListByDeleted(GridDataBound dataGrid, bool deleted)
        {
            var result = new Result<PaginatedList<ProductModel>>();

            var list = await (from product in _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                                .Include(x => x.ProductVariants).ThenInclude(v => v.ProductInventory)
                                .Include(x => x.ProductVariants).ThenInclude(v => v.VariantAttributes).ThenInclude(va => va.Attribute)
                                .Include(x => x.ProductCategories)
                                .Include(x => x.ProductManufacturers)
                                .Include(x => x.ProductAttributes)
                                .Where(x => x.Deleted == deleted)
                              select new ProductModel()
                              {
                                  Id = product.Id,
                                  Name = product.Name,
                                  SKU = product.SKU,
                                  Slug = product.Slug,
                                  CreateUserId = product.CreateUserId,
                                  UpdateUserId = product.UpdateUserId,
                                  MetaKeywords = product.MetaKeywords,
                                  MetaTitle = product.MetaTitle,
                                  FullDescription = product.FullDescription,
                                  ShortDescription = product.ShortDescription,
                                  AdminComment = product.AdminComment,
                                  MetaDescription = product.MetaDescription,
                                  DeliveryDateType = product.DeliveryDateType,
                                  TaxCategoryId = product.TaxCategoryId,
                                  TaxCategoryName = product.TaxCategory.Name,
                                  MeasureType = product.MeasureType,
                                  StockQuantity = product.ProductVariants.Sum(v => v.ProductInventory != null ? v.ProductInventory.StockQuantity - v.ProductInventory.ReservedQuantity : 0),
                                  MinStockQuantity = product.MinStockQuantity,
                                  NotifyAdminForQuantityBelow = product.NotifyAdminForQuantityBelow,
                                  OrderMinimumQuantity = product.OrderMinimumQuantity,
                                  OrderMaximumQuantity = product.OrderMaximumQuantity,
                                  CurrencyType = product.CurrencyType,
                                  AvailableStartDateTimeUtc = product.AvailableStartDateTimeUtc,
                                  AvailableEndDateTimeUtc = product.AvailableEndDateTimeUtc,
                                  DisplayOrder = product.DisplayOrder,
                                  ApprovedRatingSum = product.ApprovedRatingSum,
                                  ApprovedTotalReviews = product.ApprovedTotalReviews,
                                  HasDiscountsApplied = product.HasDiscountsApplied,
                                  MarkAsNew = product.MarkAsNew,
                                  MarkAsNewStartDateTimeUtc = product.MarkAsNewStartDateTimeUtc,
                                  MarkAsNewEndDateTimeUtc = product.MarkAsNewEndDateTimeUtc,
                                  NotReturnable = product.NotReturnable,
                                  AllowedQuantities = product.AllowedQuantities,
                                  IsTaxExempt = product.IsTaxExempt,
                                  ShowOnHomepage = product.ShowOnHomepage,
                                  IsFreeShipping = product.IsFreeShipping,
                                  AllowCustomerReviews = product.AllowCustomerReviews,
                                  DisplayStockQuantity = product.DisplayStockQuantity,
                                  DisableBuyButton = product.DisableBuyButton,
                                  DisableWishlistButton = product.DisableWishlistButton,
                                  AvailableForPreOrder = product.AvailableForPreOrder,
                                  CallForPrice = product.CallForPrice,
                                  Published = product.Published,
                                  Deleted = product.Deleted,
                                  CreatedOnUtc = product.CreatedOnUtc,
                                  UpdatedOnUtc = product.UpdatedOnUtc,
                                  ImagePreviewId = product.ImagePreviewId,
                                  ImagePreview = new FileStorage.Core.Models.FileUploadModel(product.ImagePreview),
                                  CategoryIds = product.ProductCategories.Select(c => c.CategoryId).ToList(),
                                  CategoryNames = product.ProductCategories.Select(c => c.Category.Name).ToList(),
                                  ManufacturerIds = product.ProductManufacturers.Select(c => c.ManufacturerId).ToList(),
                                  ManufacturerNames = product.ProductManufacturers.Select(c => c.Manufacturer.Name).ToList(),
                                  AttributeIds = product.ProductAttributes.Select(c => c.AttributeId).ToList(),
                                  AttributeNames = product.ProductAttributes.Select(c => c.Attribute.DisplayName).ToList(),
                                  TagIds = product.ProductProductTags.Select(c => c.ProductTagId).ToList(),
                                  TagNames = product.ProductProductTags.Select(c => c.ProductTag.Name).ToList(),
                                  Variants = product.ProductVariants.Select(v => new ProductVariantModel()
                                  {
                                      Id = v.Id,
                                      SKU = v.SKU,
                                      ProductId = v.ProductId,
                                      SellPrice = v.SellPrice,
                                      OldSellPrice = v.OldSellPrice,
                                      ProductInventory = v.ProductInventory != null ? new ProductInventoryModel()
                                      {
                                          Id = v.ProductInventory.Id,
                                          VariantId = v.ProductInventory.VariantId,
                                          StockQuantity = v.ProductInventory.StockQuantity,
                                          ReservedQuantity = v.ProductInventory.ReservedQuantity
                                      } : null,
                                      ProductAttributes = v.VariantAttributes.Select(va => new ProductAttributeModel()
                                      {
                                          Id = va.Attribute.Id,
                                          DisplayName = va.Attribute.DisplayName,
                                          Key = va.Attribute.Key,
                                          AttributeType = va.Attribute.AttributeType,
                                          DisplayOrder = va.Attribute.DisplayOrder,
                                          Description = va.Attribute.Description,
                                      }).ToList(),
                                  }).ToList(),

                              }).OrderByDescending(x => x.Id).AsNoTracking().Cacheable()
                              .ToPaginatedListAsync(dataGrid, new[] { "Name", "SKU" });

            result.Data = list;
            return result;
        }

        public async Task<Result<ProductModel>> GetById(int id)
        {
            var result = new Result<ProductModel>();
            var product = await _queryRepository.Table<Ecommerce.Core.Domain.Product>().Where(x => x.Deleted == false)
                .Include(x => x.CreateUser)
                .Include(x => x.UpdateUser)
                .Include(x => x.ProductCategories)
                .Include(x => x.ProductManufacturers)
                .Include(x => x.ProductImages)
                .Include(x => x.ProductAttributes)
                .Include(x => x.ProductProductTags).ThenInclude(x => x.ProductTag)
                .Include(x => x.ProductVariants).ThenInclude(v => v.ProductInventory)
                .Include(x => x.ProductVariants).ThenInclude(v => v.VariantAttributes).ThenInclude(va => va.Attribute)
                .Include(x => x.RelatedProduct1Navigation).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);

            var productModel = new ProductModel()
            {
                Id = product.Id,
                Name = product.Name,
                SKU = product.SKU,
                Slug = product.Slug,
                CreateUserId = product.CreateUserId,
                UpdateUserId = product.UpdateUserId,
                MetaKeywords = product.MetaKeywords,
                MetaTitle = product.MetaTitle,
                ShortDescription = product.ShortDescription,
                FullDescription = product.FullDescription,
                AdminComment = product.AdminComment,
                MetaDescription = product.MetaDescription,
                DeliveryDateType = product.DeliveryDateType,
                TaxCategoryId = product.TaxCategoryId,
                NotifyAdminForQuantityBelow = product.NotifyAdminForQuantityBelow,
                OrderMinimumQuantity = product.OrderMinimumQuantity,
                OrderMaximumQuantity = product.OrderMaximumQuantity,
                CurrencyType = product.CurrencyType,
                MeasureType = product.MeasureType,
                AvailableStartDateTimeUtc = product.AvailableStartDateTimeUtc,
                AvailableEndDateTimeUtc = product.AvailableEndDateTimeUtc,
                DisplayOrder = product.DisplayOrder,
                ApprovedRatingSum = product.ApprovedRatingSum,
                ApprovedTotalReviews = product.ApprovedTotalReviews,
                HasDiscountsApplied = product.HasDiscountsApplied,
                MarkAsNew = product.MarkAsNew,
                MarkAsNewStartDateTimeUtc = product.MarkAsNewStartDateTimeUtc,
                MarkAsNewEndDateTimeUtc = product.MarkAsNewEndDateTimeUtc,
                NotReturnable = product.NotReturnable,
                AllowedQuantities = product.AllowedQuantities,
                IsTaxExempt = product.IsTaxExempt,
                ShowOnHomepage = product.ShowOnHomepage,
                IsFreeShipping = product.IsFreeShipping,
                AllowCustomerReviews = product.AllowCustomerReviews,
                DisableBuyButton = product.DisableBuyButton,
                DisableWishlistButton = product.DisableWishlistButton,
                AvailableForPreOrder = product.AvailableForPreOrder,
                CallForPrice = product.CallForPrice,
                Published = product.Published,
                Deleted = product.Deleted,
                CreatedOnUtc = product.CreatedOnUtc,
                UpdatedOnUtc = product.UpdatedOnUtc,
                ImagePreviewId = product.ImagePreviewId,
                ImagePreview = new FileStorage.Core.Models.FileUploadModel(product.ImagePreview),
                CreateUser = new AuthorModel()
                {
                    Id = product.CreateUser?.Id,
                    Name = product.CreateUser?.Name,
                    UserName = product.CreateUser?.UserName,
                    Avatar = product.CreateUser?.Avatar
                },
                UpdateUser = new AuthorModel()
                {
                    Id = product.UpdateUser?.Id,
                    Name = product.UpdateUser?.Name,
                    UserName = product.UpdateUser?.UserName,
                    Avatar = product.UpdateUser?.Avatar
                },
                CategoryIds = product.ProductCategories.Select(cat => cat.CategoryId).ToList(),
                ManufacturerIds = product.ProductManufacturers.Select(cat => cat.ManufacturerId).ToList(),
                Images = product.ProductImages.OrderBy(pi => pi.DisplayOrder).Select(pi => new ProductImageModel()
                {
                    ImageId = pi.ImageId,
                    DisplayOrder = pi.DisplayOrder
                }).ToList(),
                AttributeIds = product.ProductAttributes.Select(cat => cat.AttributeId).ToList(),
                RelatedProductIds = product.RelatedProduct1Navigation.Select(cat => cat.ProductId2).ToList(),
                TagIds = product.ProductProductTags.Select(c => c.ProductTagId).ToList(),

                StockQuantity = product.ProductVariants.Sum(v => v.ProductInventory != null ? v.ProductInventory.StockQuantity - v.ProductInventory.ReservedQuantity : 0),
                MinStockQuantity = product.MinStockQuantity,
                DisplayStockQuantity = product.DisplayStockQuantity,
                Variants = product.ProductVariants.Select(v => new ProductVariantModel()
                {
                    Id = v.Id,
                    SKU = v.SKU,
                    ProductId = v.ProductId,
                    SellPrice = v.SellPrice,
                    OldSellPrice = v.OldSellPrice,
                    ProductInventory = new ProductInventoryModel()
                    {
                        Id = v.ProductInventory.Id,
                        VariantId = v.ProductInventory.VariantId,
                        StockQuantity = v.ProductInventory.StockQuantity,
                        ReservedQuantity = v.ProductInventory.ReservedQuantity
                    },
                    ProductAttributes = v.VariantAttributes != null ? v.VariantAttributes.Select(va => new ProductAttributeModel()
                    {
                        Id = va.Attribute.Id,
                        DisplayName = va.Attribute.DisplayName,
                        Key = va.Attribute.Key,
                        AttributeType = va.Attribute.AttributeType,
                        DisplayOrder = va.Attribute.DisplayOrder,
                        Description = va.Attribute.Description,
                    }).ToList() : []
                }).ToList(),
            };
            result.Data = productModel;
            return result;
        }

        public async Task<Result<List<ProductModel>>> GetByIds(int[] ids)
        {
            var result = new Result<List<ProductModel>>();
            if (ids.Length == 0)
                return result;

            var products = await _queryRepository.Table<Ecommerce.Core.Domain.Product>().Where(x => ids.Contains(x.Id)).Select(x => new ProductModel()
            {
                Id = x.Id,
                Name = x.Id + " | " + x.Name,
                ImagePreviewId = x.ProductImages.OrderBy(v => v.DisplayOrder).FirstOrDefault().ImageId,
            }).AsNoTracking().ToListAsync();
            result.Data = products;
            return result;
        }

        public async Task<Result<List<ProductModel>>> GetProductsByInput(string input)
        {
            var result = new Result<List<ProductModel>>();
            var quary = _queryRepository.Table<Ecommerce.Core.Domain.Product>().Where(x => x.Published == true && x.Deleted == false);

            quary = ApplyProductSearch(quary, input);

            var list = await quary.Take(10).Select(x => new ProductModel()
            {
                Id = x.Id,
                Name = x.Id + " | " + x.Name,
            }).AsNoTracking().ToListAsync();

            result.Data = list;
            return result;
        }

        /// <summary>
        /// Case-insensitive multi-term product search across product fields and related entities
        /// (categories, manufacturers, tags, attributes, variants, bundles, tax, discounts).
        /// Each term must match at least one source (AND across terms).
        /// Implemented as UNION of product-id lookups so PostgreSQL can plan each source separately
        /// instead of one giant OR of EXISTS subqueries.
        /// </summary>
        private IQueryable<Ecommerce.Core.Domain.Product> ApplyProductSearch(
            IQueryable<Ecommerce.Core.Domain.Product> query,
            string? searchInput)
        {
            if (string.IsNullOrWhiteSpace(searchInput))
                return query;

            var terms = searchInput
                .Split([' ', '\t', '\r', '\n', ',', ';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(t => t.Trim())
                .Where(t => t.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(8)
                .Select(EscapeLikePattern)
                .Where(t => t.Length > 0)
                .ToArray();

            if (terms.Length == 0)
                return query;

            foreach (var term in terms)
            {
                var matchingIds = GetProductIdsMatchingTerm(term);
                query = query.Where(x => matchingIds.Contains(x.Id));
            }

            return query;
        }

        /// <summary>
        /// Builds a UNION of product IDs that match a single search term across product + related tables.
        /// </summary>
        private IQueryable<int> GetProductIdsMatchingTerm(string term)
        {
            const string escape = "\\";
            var pattern = $"%{term}%";
            var hasId = int.TryParse(term, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedId) && parsedId > 0;
            // Long-text columns only for terms with enough signal (avoids expensive scans on 1–2 char noise)
            var deep = term.Length >= 3;

            var products = _queryRepository.Table<Ecommerce.Core.Domain.Product>().AsNoTracking();

            IQueryable<int> ids = products
                .Where(x =>
                    !x.Deleted &&
                    ((hasId && x.Id == parsedId) ||
                     EF.Functions.ILike(x.Name, pattern, escape) ||
                     EF.Functions.ILike(x.SKU, pattern, escape) ||
                     (x.MetaKeywords != null && EF.Functions.ILike(x.MetaKeywords, pattern, escape)) ||
                     (x.MetaTitle != null && EF.Functions.ILike(x.MetaTitle, pattern, escape)) ||
                     (x.MetaDescription != null && EF.Functions.ILike(x.MetaDescription, pattern, escape)) ||
                     (x.ShortDescription != null && EF.Functions.ILike(x.ShortDescription, pattern, escape)) ||
                     (deep && x.FullDescription != null && EF.Functions.ILike(x.FullDescription, pattern, escape)) ||
                     (x.TaxCategory != null && EF.Functions.ILike(x.TaxCategory.Name, pattern, escape))))
                .Select(x => x.Id);

            ids = ids.Union(
                _queryRepository.Table<ProductCategory>().AsNoTracking()
                    .Where(pc =>
                        !pc.Product.Deleted &&
                        (EF.Functions.ILike(pc.Category.Name, pattern, escape) ||
                         EF.Functions.ILike(pc.Category.Key, pattern, escape) ||
                         (pc.Category.MetaTitle != null && EF.Functions.ILike(pc.Category.MetaTitle, pattern, escape)) ||
                         (pc.Category.MetaKeywords != null && EF.Functions.ILike(pc.Category.MetaKeywords, pattern, escape)) ||
                         (pc.Category.MetaDescription != null && EF.Functions.ILike(pc.Category.MetaDescription, pattern, escape)) ||
                         (deep && pc.Category.Description != null && EF.Functions.ILike(pc.Category.Description, pattern, escape)) ||
                         (pc.Category.ParentCategory != null &&
                          (EF.Functions.ILike(pc.Category.ParentCategory.Name, pattern, escape) ||
                           EF.Functions.ILike(pc.Category.ParentCategory.Key, pattern, escape)))))
                    .Select(pc => pc.ProductId));

            ids = ids.Union(
                _queryRepository.Table<ProductManufacturer>().AsNoTracking()
                    .Where(pm =>
                        !pm.Product.Deleted &&
                        (EF.Functions.ILike(pm.Manufacturer.Name, pattern, escape) ||
                         (pm.Manufacturer.MetaTitle != null && EF.Functions.ILike(pm.Manufacturer.MetaTitle, pattern, escape)) ||
                         (pm.Manufacturer.MetaKeywords != null && EF.Functions.ILike(pm.Manufacturer.MetaKeywords, pattern, escape)) ||
                         (pm.Manufacturer.MetaDescription != null && EF.Functions.ILike(pm.Manufacturer.MetaDescription, pattern, escape)) ||
                         (deep && pm.Manufacturer.Description != null && EF.Functions.ILike(pm.Manufacturer.Description, pattern, escape))))
                    .Select(pm => pm.ProductId));

            ids = ids.Union(
                _queryRepository.Table<ProductProductTag>().AsNoTracking()
                    .Where(pt =>
                        !pt.Product.Deleted &&
                        (EF.Functions.ILike(pt.ProductTag.Name, pattern, escape) ||
                         EF.Functions.ILike(pt.ProductTag.Key, pattern, escape)))
                    .Select(pt => pt.ProductId));

            ids = ids.Union(
                _queryRepository.Table<ProductProductAttribute>().AsNoTracking()
                    .Where(pa =>
                        !pa.Product.Deleted &&
                        (EF.Functions.ILike(pa.Attribute.DisplayName, pattern, escape) ||
                         EF.Functions.ILike(pa.Attribute.Key, pattern, escape) ||
                         (pa.Attribute.Description != null && EF.Functions.ILike(pa.Attribute.Description, pattern, escape))))
                    .Select(pa => pa.ProductId));

            ids = ids.Union(
                _queryRepository.Table<Ecommerce.Core.Domain.ProductVariant>().AsNoTracking()
                    .Where(v =>
                        !v.Product.Deleted &&
                        (EF.Functions.ILike(v.SKU, pattern, escape) ||
                         v.VariantAttributes.Any(va =>
                             EF.Functions.ILike(va.Attribute.DisplayName, pattern, escape) ||
                             EF.Functions.ILike(va.Attribute.Key, pattern, escape) ||
                             (va.Attribute.Description != null && EF.Functions.ILike(va.Attribute.Description, pattern, escape)))))
                    .Select(v => v.ProductId));

            ids = ids.Union(
                _queryRepository.Table<ProductBundle>().AsNoTracking()
                    .Where(pb =>
                        !pb.Product.Deleted &&
                        (EF.Functions.ILike(pb.Bundle.Name, pattern, escape) ||
                         (deep && pb.Bundle.Description != null && EF.Functions.ILike(pb.Bundle.Description, pattern, escape))))
                    .Select(pb => pb.ProductId));

            ids = ids.Union(
                _queryRepository.Table<DiscountProduct>().AsNoTracking()
                    .Where(dp =>
                        !dp.Product.Deleted &&
                        dp.Discount.IsActive &&
                        (EF.Functions.ILike(dp.Discount.Name, pattern, escape) ||
                         (dp.Discount.CouponCode != null && EF.Functions.ILike(dp.Discount.CouponCode, pattern, escape))))
                    .Select(dp => dp.ProductId));

            return ids;
        }

        private static string EscapeLikePattern(string value)
        {
            return value
                .Replace(@"\", @"\\", StringComparison.Ordinal)
                .Replace("%", @"\%", StringComparison.Ordinal)
                .Replace("_", @"\_", StringComparison.Ordinal);
        }

        public async Task<Result<List<ProductInventoryStockModel>>> GetProductStockByIds(int[] ids)
        {
            var result = new Result<List<ProductInventoryStockModel>>();
            if (ids.Length == 0)
            {
                result.Data = new List<ProductInventoryStockModel>();
                return result;
            }

            var stocks = await _queryRepository.Table<Ecommerce.Core.Domain.ProductVariant>()
                .Where(x => ids.Contains(x.Id))
                .Select(x => new ProductInventoryStockModel
                {
                    ProductVariableId = x.Id,
                    StockQuantity = x.ProductInventory.StockQuantity - x.ProductInventory.ReservedQuantity
                })
                .AsNoTracking()
                .ToListAsync();

            result.Data = stocks;
            return result;
        }

        public async Task<Result<ProductModel>> Add(ProductModel productModel)
        {
            var result = new Result<ProductModel>();

            // Only omitted values on new products inherit shop defaults.
            if (productModel.CurrencyType == 0) productModel.CurrencyType = _shop.Current.Unit;
            if (productModel.MeasureType == 0) productModel.MeasureType = _shop.Current.DefaultMeasure;
            var validationErrors = await ValidateProductModel(productModel);
            if (validationErrors.Count > 0)
            {
                result.Status = ResultStatusEnum.InvalidValidation;
                result.Message = _sharedlocalizer["ValidationFailed"];
                result.Errors.AddRange(validationErrors);
                return result;
            }

            productModel.Slug = HydraHelper.Slugify(
                string.IsNullOrWhiteSpace(productModel.Slug) ? productModel.Name : productModel.Slug);
            if (string.IsNullOrEmpty(productModel.Slug))
            {
                result.Message = _sharedlocalizer["ValidationFailed"];
                result.Errors.Add(new Error(nameof(productModel.Slug), _sharedlocalizer["ProductSlugInvalid"]));
                result.Status = ResultStatusEnum.InvalidValidation;
                return result;
            }

            var isSlugExist = _queryRepository.Table<Ecommerce.Core.Domain.Product>().Any(x => x.Slug == productModel.Slug);
            if (isSlugExist)
            {
                result.Message = _sharedlocalizer["ValidationFailed"];
                result.Errors.Add(new Error(nameof(productModel.Slug), _sharedlocalizer["ProductSlugAlreadyExists"]));
                result.Status = ResultStatusEnum.InvalidValidation;
                return result;
            }

            if (productModel.Published)
            {
                var isNameExist = _queryRepository.Table<Ecommerce.Core.Domain.Product>().Any(x => x.Name == productModel.Name);
                if (isNameExist)
                {
                    result.Message = _sharedlocalizer["ValidationFailed"];
                    result.Errors.Add(new Error(nameof(productModel.Name), _sharedlocalizer["ProductNameAlreadyExists"]));
                    result.Status = ResultStatusEnum.InvalidValidation;
                    return result;
                }

                var isSkuExist = _queryRepository.Table<Ecommerce.Core.Domain.Product>().Any(x => x.SKU == productModel.SKU);
                if (isSkuExist)
                {
                    result.Message = _sharedlocalizer["ValidationFailed"];
                    result.Errors.Add(new Error(nameof(productModel.SKU), _sharedlocalizer["ProductSkuAlreadyExists"]));
                    result.Status = ResultStatusEnum.InvalidValidation;
                    return result;
                }
            }

            var currentDateTime = DateTime.UtcNow;

            var product = new Ecommerce.Core.Domain.Product
            {
                Name = productModel.Name,
                SKU = productModel.SKU,
                Slug = productModel.Slug,
                CreateUserId = productModel.CreateUserId,
                MetaKeywords = productModel.MetaKeywords,
                MetaTitle = productModel.MetaTitle,
                ShortDescription = productModel.ShortDescription,
                FullDescription = productModel.FullDescription,
                AdminComment = productModel.AdminComment,
                MetaDescription = productModel.MetaDescription,
                DeliveryDateType = productModel.DeliveryDateType,
                TaxCategoryId = productModel.TaxCategoryId,
                MinStockQuantity = productModel.MinStockQuantity,
                DisplayStockQuantity = productModel.DisplayStockQuantity,
                NotifyAdminForQuantityBelow = productModel.NotifyAdminForQuantityBelow,
                OrderMinimumQuantity = productModel.OrderMinimumQuantity,
                OrderMaximumQuantity = productModel.OrderMaximumQuantity,
                CurrencyType = productModel.CurrencyType,
                MeasureType = productModel.MeasureType,
                ImagePreviewId = productModel.ImagePreviewId,
                AvailableStartDateTimeUtc = productModel.AvailableStartDateTimeUtc != null ? productModel.AvailableStartDateTimeUtc.Value : currentDateTime,
                AvailableEndDateTimeUtc = productModel.AvailableEndDateTimeUtc,
                DisplayOrder = productModel.DisplayOrder,
                ApprovedRatingSum = productModel.ApprovedRatingSum,
                ApprovedTotalReviews = productModel.ApprovedTotalReviews,
                HasDiscountsApplied = productModel.HasDiscountsApplied,
                MarkAsNew = productModel.MarkAsNew,
                MarkAsNewStartDateTimeUtc = productModel.MarkAsNewStartDateTimeUtc,
                MarkAsNewEndDateTimeUtc = productModel.MarkAsNewEndDateTimeUtc,
                NotReturnable = productModel.NotReturnable,
                AllowedQuantities = productModel.AllowedQuantities,
                IsTaxExempt = productModel.IsTaxExempt,
                ShowOnHomepage = productModel.ShowOnHomepage,
                IsFreeShipping = productModel.IsFreeShipping,
                AllowCustomerReviews = productModel.AllowCustomerReviews,
                DisableBuyButton = productModel.DisableBuyButton,
                DisableWishlistButton = productModel.DisableWishlistButton,
                AvailableForPreOrder = productModel.AvailableForPreOrder,
                CallForPrice = productModel.CallForPrice,
                Published = productModel.Published,
                Deleted = false,
                CreatedOnUtc = currentDateTime,
                UpdatedOnUtc = null
            };

            await using var transaction = await _commandRepository.BeginTransactionAsync();
            try
            {
                await _commandRepository.InsertAsync(product);
                await _commandRepository.SaveChangesAsync();

                var pid = product.Id;

                var categories = productModel.CategoryIds
                    .Select((catId, idx) => new ProductCategory { ProductId = pid, CategoryId = catId, DisplayOrder = idx })
                    .ToList();

                var manufacturers = productModel.ManufacturerIds
                    .Select((mId, idx) => new ProductManufacturer { ProductId = pid, ManufacturerId = mId, DisplayOrder = idx })
                    .ToList();

                var images = productModel.Images
                    .Select((img, idx) => new ProductImage { ProductId = pid, ImageId = img.ImageId, DisplayOrder = img.DisplayOrder != 0 ? img.DisplayOrder : idx })
                    .ToList();

                var attributes = productModel.AttributeIds
                    .Select(attrId => new ProductProductAttribute { ProductId = pid, AttributeId = attrId })
                    .ToList();

                var related = productModel.RelatedProductIds
                    .Select((rid, idx) => new RelatedProduct { ProductId1 = pid, ProductId2 = rid, DisplayOrder = idx })
                    .ToList();

                var tags = productModel.TagIds
                    .Select(tagId => new ProductProductTag { ProductId = pid, ProductTagId = tagId })
                    .ToList();

                if (images.Any()) await _commandRepository.InsertRangeAsync(images);
                if (attributes.Any()) await _commandRepository.InsertRangeAsync(attributes);
                if (related.Any()) await _commandRepository.InsertRangeAsync(related);
                if (tags.Any()) await _commandRepository.InsertRangeAsync(tags);

                await _commandRepository.InsertRangeAsync(categories);
                await _commandRepository.InsertRangeAsync(manufacturers);

                // Create variants with their inventory and attributes
                foreach (var variantModel in productModel.Variants)
                {
                    var variant = new ProductVariant
                    {
                        SKU = variantModel.SKU,
                        ProductId = pid,
                        SellPrice = variantModel.SellPrice,
                        OldSellPrice = variantModel.OldSellPrice
                    };
                    await _commandRepository.InsertAsync(variant);
                    await _commandRepository.SaveChangesAsync();

                    if (variantModel.ProductInventory != null)
                    {
                        await _commandRepository.InsertAsync(new ProductInventory
                        {
                            VariantId = variant.Id,
                            StockQuantity = variantModel.ProductInventory.StockQuantity,
                            ReservedQuantity = variantModel.ProductInventory.ReservedQuantity,
                            CreatedDatetime = currentDateTime
                        });
                    }

                    foreach (var attrModel in variantModel.ProductAttributes)
                    {
                        await _commandRepository.InsertAsync(new ProductVariantAttribute
                        {
                            VariantId = variant.Id,
                            AttributeId = attrModel.Id
                        });
                    }
                }
                await _commandRepository.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception e)
            {
                await transaction.RollbackAsync();
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }

            result.Data = productModel;
            return result;
        }

        public async Task<Result<ProductModel>> Update(ProductModel productModel)
        {
            var result = new Result<ProductModel>();
            try
            {
                var validationErrors = await ValidateProductModel(productModel);
                if (validationErrors.Count > 0)
                {
                    result.Status = ResultStatusEnum.InvalidValidation;
                    result.Message = validationErrors.First().Description;
                    result.Errors.AddRange(validationErrors);
                    return result;
                }

                productModel.Slug = HydraHelper.Slugify(
                    string.IsNullOrWhiteSpace(productModel.Slug) ? productModel.Name : productModel.Slug);
                if (string.IsNullOrEmpty(productModel.Slug))
                {
                    result.Message = _sharedlocalizer["ValidationFailed"];
                    result.Errors.Add(new Error(nameof(productModel.Slug), _sharedlocalizer["ProductSlugInvalid"]));
                    result.Status = ResultStatusEnum.InvalidValidation;
                    return result;
                }

                var isSlugExist = _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                    .Any(x => x.Id != productModel.Id && x.Slug == productModel.Slug);
                if (isSlugExist)
                {
                    result.Message = _sharedlocalizer["ValidationFailed"];
                    result.Errors.Add(new Error(nameof(productModel.Slug), _sharedlocalizer["ProductSlugAlreadyExists"]));
                    result.Status = ResultStatusEnum.InvalidValidation;
                    return result;
                }

                if (productModel.Published)
                {
                    var isNameExist = _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                        .Any(x => x.Id != productModel.Id && x.Name == productModel.Name);
                    if (isNameExist)
                    {
                        result.Message = _sharedlocalizer["ValidationFailed"];
                        result.Errors.Add(new Error(nameof(productModel.Name), _sharedlocalizer["ProductNameAlreadyExists"]));
                        result.Status = ResultStatusEnum.InvalidValidation;
                        return result;
                    }

                    var isSkuExist = _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                        .Any(x => x.Id != productModel.Id && x.SKU == productModel.SKU);
                    if (isSkuExist)
                    {
                        result.Message = _sharedlocalizer["ValidationFailed"];
                        result.Errors.Add(new Error(nameof(productModel.SKU), _sharedlocalizer["ProductSkuAlreadyExists"]));
                        result.Status = ResultStatusEnum.InvalidValidation;
                        return result;
                    }
                }

                var transaction = await _commandRepository.BeginTransactionAsync();
                try
                {
                    var product = await _queryRepository.Table<Ecommerce.Core.Domain.Product>().FirstOrDefaultAsync(x => x.Id == productModel.Id);
                    if (product is null)
                    {
                        result.Status = ResultStatusEnum.NotFound;
                        result.Message = _sharedlocalizer["ProductNotFound"];
                        return result;
                    }

                    var currentDateTime = DateTime.UtcNow;

                    // Reject stale edits that would silently relabel all variant prices.
                    if (product.CurrencyType != productModel.CurrencyType &&
                        (productModel.RepricedFrom != product.CurrencyType || productModel.CurrencyType != _shop.Current.Unit ||
                         productModel.Variants.Any(v => v.SellPrice <= 0)))
                    {
                        await transaction.RollbackAsync();
                        result.Status = ResultStatusEnum.InvalidValidation;
                        result.Message = _sharedlocalizer["CurrencyRepriceRequired"];
                        return result;
                    }

                    product.UpdateUserId = productModel.UpdateUserId;
                    product.UpdatedOnUtc = currentDateTime;

                    product.Name = productModel.Name;
                    product.SKU = productModel.SKU;
                    product.Slug = productModel.Slug;
                    product.ShortDescription = productModel.ShortDescription;
                    product.FullDescription = productModel.FullDescription;
                    product.ImagePreviewId = productModel.ImagePreviewId;

                    product.MetaKeywords = productModel.MetaKeywords;
                    product.MetaTitle = productModel.MetaTitle;
                    product.MetaDescription = productModel.MetaDescription;

                    product.AdminComment = productModel.AdminComment;
                    product.NotifyAdminForQuantityBelow = productModel.NotifyAdminForQuantityBelow;
                    product.OrderMinimumQuantity = productModel.OrderMinimumQuantity;
                    product.OrderMaximumQuantity = productModel.OrderMaximumQuantity;
                    product.AvailableEndDateTimeUtc = productModel.AvailableEndDateTimeUtc;
                    product.DisplayOrder = productModel.DisplayOrder;
                    product.ApprovedRatingSum = productModel.ApprovedRatingSum;
                    product.ApprovedTotalReviews = productModel.ApprovedTotalReviews;
                    product.HasDiscountsApplied = productModel.HasDiscountsApplied;
                    product.MarkAsNew = productModel.MarkAsNew;
                    product.MarkAsNewStartDateTimeUtc = productModel.MarkAsNewStartDateTimeUtc;
                    product.MarkAsNewEndDateTimeUtc = productModel.MarkAsNewEndDateTimeUtc;
                    product.NotReturnable = productModel.NotReturnable;
                    product.AllowedQuantities = productModel.AllowedQuantities;
                    product.IsTaxExempt = productModel.IsTaxExempt;
                    product.ShowOnHomepage = productModel.ShowOnHomepage;
                    product.IsFreeShipping = productModel.IsFreeShipping;
                    product.AllowCustomerReviews = productModel.AllowCustomerReviews;
                    product.DisableBuyButton = productModel.DisableBuyButton;
                    product.DisableWishlistButton = productModel.DisableWishlistButton;
                    product.AvailableForPreOrder = productModel.AvailableForPreOrder;
                    product.CallForPrice = productModel.CallForPrice;
                    product.Published = productModel.Published;

                    product.DeliveryDateType = productModel.DeliveryDateType;
                    product.TaxCategoryId = productModel.TaxCategoryId;
                    product.MeasureType = productModel.MeasureType;

                    product.CurrencyType = productModel.CurrencyType;

                    product.DisplayStockQuantity = productModel.DisplayStockQuantity;
                    product.MinStockQuantity = productModel.MinStockQuantity;

                    if (product.AvailableStartDateTimeUtc != productModel.AvailableStartDateTimeUtc)
                        product.AvailableStartDateTimeUtc = productModel.AvailableStartDateTimeUtc != null ?
                            productModel.AvailableStartDateTimeUtc.Value : currentDateTime;

                    _commandRepository.Update(product);

                    await UpdateProductCategory(product.Id, productModel.CategoryIds.ToArray());
                    await UpdateProductAttribute(product.Id, productModel.AttributeIds.ToArray());
                    await UpdateProductManufacturer(product.Id, productModel.ManufacturerIds.ToArray());
                    await UpdateProductPicture(product.Id, productModel.Images.ToArray());
                    await UpdateProductTags(product.Id, productModel.TagIds.ToArray());
                    await UpdateRelatedProducts(product.Id, productModel.RelatedProductIds.ToArray());
                    await UpdateProductVariants(product.Id, productModel.Variants);

                    _commandRepository.SaveChanges();
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }

                result.Data = productModel;
                return result;
            }
            catch (Exception e)
            {
                result.Message = e.Message;
                result.Status = ResultStatusEnum.ExceptionThrowed;
                return result;
            }
        }

        private async Task<Result> UpdateProductCategory(int productId, int[] newCategories)
        {
            var result = new Result();
            try
            {
                var productCategories = _queryRepository.Table<ProductCategory>().AsNoTracking().Where(x => x.ProductId == productId).ToList();
                var currentCategories = productCategories.Select(x => x.CategoryId).ToArray();

                if (!newCategories.SequenceEqual(currentCategories))
                {
                    var toRemove = productCategories.Where(x => !newCategories.Contains(x.CategoryId)).ToList();
                    var toAdd = newCategories.Where(id => !currentCategories.Contains(id)).ToList();

                    foreach (var cat in toRemove)
                        _commandRepository.Delete(cat);

                    foreach (var id in toAdd)
                        await _commandRepository.InsertAsync(new ProductCategory() { ProductId = productId, CategoryId = id });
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

        private async Task<Result> UpdateProductManufacturer(int productId, int[] newManufacturers)
        {
            var result = new Result();
            try
            {
                var productManufacturers = _queryRepository.Table<ProductManufacturer>().AsNoTracking().Where(x => x.ProductId == productId).ToList();
                var currentManufacturers = productManufacturers.Select(x => x.ManufacturerId).ToArray();

                if (!newManufacturers.SequenceEqual(currentManufacturers))
                {
                    foreach (var cat in productManufacturers)
                        _commandRepository.Delete(cat);

                    foreach (var id in newManufacturers)
                        await _commandRepository.InsertAsync(new ProductManufacturer() { ProductId = productId, ManufacturerId = id });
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

        private async Task<Result> UpdateProductTags(int productId, int[] newTags)
        {
            var result = new Result();
            try
            {
                var productProductTags = _queryRepository.Table<ProductProductTag>().AsNoTracking().Where(x => x.ProductId == productId).ToList();
                var currentProductTags = productProductTags.Select(x => x.ProductTagId).ToArray();

                if (!newTags.SequenceEqual(currentProductTags))
                {
                    foreach (var cat in productProductTags)
                        _commandRepository.Delete(cat);

                    foreach (var id in newTags)
                        await _commandRepository.InsertAsync(new ProductProductTag() { ProductId = productId, ProductTagId = id });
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

        private async Task<Result> UpdateProductAttribute(int productId, int[] newAttributes)
        {
            var result = new Result();
            try
            {
                var productAttributes = _queryRepository.Table<ProductProductAttribute>().AsNoTracking().Where(x => x.ProductId == productId).ToList();
                var currentAttributes = productAttributes.Select(x => x.AttributeId).ToArray();

                if (!newAttributes.SequenceEqual(currentAttributes))
                {
                    foreach (var cat in productAttributes)
                        _commandRepository.Delete(cat);

                    foreach (var id in newAttributes)
                        await _commandRepository.InsertAsync(new ProductProductAttribute() { ProductId = productId, AttributeId = id });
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

        private async Task<Result> UpdateProductPicture(int productId, ProductImageModel[] newPictures)
        {
            var result = new Result();
            try
            {
                var productPictures = _queryRepository.Table<ProductImage>().AsNoTracking().Where(x => x.ProductId == productId).ToList();
                var currentOrderedIds = productPictures.OrderBy(x => x.DisplayOrder).Select(x => x.ImageId).ToArray();
                var newOrderedIds = newPictures.OrderBy(x => x.DisplayOrder).Select(x => x.ImageId).ToArray();

                if (!currentOrderedIds.SequenceEqual(newOrderedIds))
                {
                    foreach (var pic in productPictures)
                        _commandRepository.Delete(pic);


                    var ordered = newPictures.OrderBy(x => x.DisplayOrder).ToList();
                    for (int i = 0; i < ordered.Count; i++)
                    {
                        var np = ordered[i];
                        await _commandRepository.InsertAsync(new ProductImage()
                        {
                            ProductId = productId,
                            ImageId = np.ImageId,
                            DisplayOrder = np.DisplayOrder != 0 ? np.DisplayOrder : i
                        });
                    }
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

        private async Task<Result> UpdateProductVariants(int productId, List<ProductVariantModel> newVariants)
        {
            var result = new Result();
            try
            {
                var existingVariants = await _queryRepository.Table<ProductVariant>()
                    .Include(v => v.ProductInventory)
                    .Include(v => v.VariantAttributes)
                    .Where(v => v.ProductId == productId).AsNoTracking().ToListAsync();

                var existingById = existingVariants.ToDictionary(v => v.Id);

                // Delete variants not in the incoming list
                foreach (var variant in existingVariants.Where(v => !newVariants.Any(nv => nv.Id == v.Id)))
                    _commandRepository.Delete(variant);

                var datetime = DateTime.UtcNow;

                foreach (var variantModel in newVariants)
                {
                    if (variantModel.Id > 0 && existingById.ContainsKey(variantModel.Id))
                    {
                        // Update existing variant
                        var existing = existingById[variantModel.Id];

                        if (existing.SKU != variantModel.SKU ||
                            existing.SellPrice != variantModel.SellPrice ||
                            existing.OldSellPrice != variantModel.OldSellPrice)
                        {
                            existing.SKU = variantModel.SKU.ToUpper();
                            existing.SellPrice = variantModel.SellPrice;
                            existing.OldSellPrice = variantModel.OldSellPrice;
                            _commandRepository.Update(existing);
                        }

                        // Update inventory
                        if (variantModel.ProductInventory != null)
                        {
                            if (existing.ProductInventory != null)
                            {
                                if (existing.ProductInventory.StockQuantity != variantModel.ProductInventory.StockQuantity ||
                                    existing.ProductInventory.ReservedQuantity != variantModel.ProductInventory.ReservedQuantity)
                                {
                                    existing.ProductInventory.StockQuantity = variantModel.ProductInventory.StockQuantity;
                                    existing.ProductInventory.ReservedQuantity = variantModel.ProductInventory.ReservedQuantity;
                                    _commandRepository.Update(existing.ProductInventory);
                                }
                            }
                            else
                            {
                                await _commandRepository.InsertAsync(new ProductInventory
                                {
                                    VariantId = existing.Id,
                                    StockQuantity = variantModel.ProductInventory.StockQuantity,
                                    ReservedQuantity = variantModel.ProductInventory.ReservedQuantity,
                                    CreatedDatetime = datetime
                                });
                            }
                        }
                        else if (existing.ProductInventory != null)
                            _commandRepository.Delete(existing.ProductInventory);

                        // Update variant attributes
                        var existingAttrIds = existing.VariantAttributes.Select(va => va.AttributeId).ToArray();
                        var newAttrIds = variantModel.ProductAttributes.Select(a => a.Id).ToArray();

                        if (!existingAttrIds.SequenceEqual(newAttrIds))
                        {
                            foreach (var va in existing.VariantAttributes)
                                _commandRepository.Delete(va);


                            foreach (var attrId in newAttrIds)
                            {
                                await _commandRepository.InsertAsync(new ProductVariantAttribute
                                {
                                    VariantId = existing.Id,
                                    AttributeId = attrId
                                });
                            }
                        }
                    }
                    else
                    {
                        // Insert new variant
                        var newVariant = new ProductVariant
                        {
                            SKU = variantModel.SKU,
                            ProductId = productId,
                            SellPrice = variantModel.SellPrice,
                            OldSellPrice = variantModel.OldSellPrice
                        };
                        await _commandRepository.InsertAsync(newVariant);
                        await _commandRepository.SaveChangesAsync();

                        if (variantModel.ProductInventory != null)
                        {
                            await _commandRepository.InsertAsync(new ProductInventory
                            {
                                VariantId = newVariant.Id,
                                StockQuantity = variantModel.ProductInventory.StockQuantity,
                                ReservedQuantity = variantModel.ProductInventory.ReservedQuantity,
                                CreatedDatetime = datetime
                            });
                        }

                        foreach (var attrModel in variantModel.ProductAttributes)
                        {
                            await _commandRepository.InsertAsync(new ProductVariantAttribute
                            {
                                VariantId = newVariant.Id,
                                AttributeId = attrModel.Id
                            });
                        }
                    }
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

        private async Task<Result> UpdateRelatedProducts(int productId, int[] newRelateds)
        {
            var result = new Result();
            try
            {
                var productRelateds = _queryRepository.Table<RelatedProduct>().Where(x => x.ProductId1 == productId).AsNoTracking().ToList();
                var currentRelateds = productRelateds.Select(x => x.ProductId2).ToArray();

                if (!newRelateds.SequenceEqual(currentRelateds))
                {
                    foreach (var cat in productRelateds)
                        _commandRepository.Delete(cat);

                    foreach (var id in newRelateds)
                        await _commandRepository.InsertAsync(new RelatedProduct() { ProductId1 = productId, ProductId2 = id });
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

        private async Task<List<Error>> ValidateProductModel(ProductModel productModel)
        {
            var errors = new List<Error>();

            if (string.IsNullOrWhiteSpace(productModel.Name))
                errors.Add(new Error(nameof(productModel.Name), "Product name is required."));

            if (string.IsNullOrWhiteSpace(productModel.SKU))
                errors.Add(new Error(nameof(productModel.SKU), "Product Sku is required."));

            if (!productModel.ManufacturerIds.Any())
                errors.Add(new Error(nameof(productModel.ManufacturerIds), "Manufacturer is required."));

            if (!productModel.CategoryIds.Any())
                errors.Add(new Error(nameof(productModel.CategoryIds), "Category is required."));

            if (productModel.MeasureType == null)
                errors.Add(new Error(nameof(productModel.MeasureType), "MeasureType is required."));

            if (productModel.CurrencyType == null)
                errors.Add(new Error(nameof(productModel.CurrencyType), "CurrencyType is required."));

            if (!productModel.Variants.Any())
                errors.Add(new Error(nameof(productModel.Variants), "At least one variant is required."));

            if (!await VariantRules.ValidAsync(_queryRepository,
                productModel.Variants.Select(v => v.ProductAttributes.Select(a => a.Id))))
                errors.Add(new Error(nameof(productModel.Variants), "Use one enabled variant value per type."));

            var seenVariantAttributeSets = new HashSet<string>();

            for (int i = 0; i < productModel.Variants.Count; i++)
            {
                var variant = productModel.Variants[i];
                if (string.IsNullOrWhiteSpace(variant.SKU))
                    errors.Add(new Error(nameof(productModel.Variants), "Variant SKU is required."));
                if (variant.SellPrice < 0)
                    errors.Add(new Error(nameof(productModel.Variants), "SellPrice cannot be negative."));
                if (variant.OldSellPrice < 0)
                    errors.Add(new Error(nameof(productModel.Variants), "OldSellPrice cannot be negative."));
                if (variant.ProductInventory == null)
                    errors.Add(new Error(nameof(productModel.Variants), "Variant inventory is required."));
                else if (variant.ProductInventory.StockQuantity < 0)
                    errors.Add(new Error(nameof(productModel.Variants), "StockQuantity cannot be negative."));

                // Check for duplicate attribute types within the same variant (e.g. two Sizes or two Colors)
                var attributeTypes = variant.ProductAttributes
                    .GroupBy(a => a.AttributeType)
                    .Where(g => g.Count() > 1);
                foreach (var group in attributeTypes)
                {
                    errors.Add(new Error(nameof(productModel.Variants), $"Variant cannot have duplicate attribute type '{group.Key}'."));
                }

                // Check for duplicate variants (same set of attribute IDs)
                var sortedAttrIds = variant.ProductAttributes.Select(a => a.Id).OrderBy(x => x);
                var key = string.Join(",", sortedAttrIds);
                if (!seenVariantAttributeSets.Add(key))
                {
                    errors.Add(new Error(nameof(productModel.Variants), "Duplicate variant detected. Two variants cannot have the same attribute combination."));
                }
            }

            return errors;
        }

        public async Task<Result> Delete(int id)
        {
            var result = new Result();
            var product = await _queryRepository.Table<Ecommerce.Core.Domain.Product>().FirstOrDefaultAsync(x => x.Id == id);
            if (product is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ProductNotFound"];
                return result;
            }
            product.Deleted = true;
            _commandRepository.Update(product);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result> Restore(int id)
        {
            var result = new Result();
            var product = await _queryRepository.Table<Ecommerce.Core.Domain.Product>().FirstOrDefaultAsync(x => x.Id == id);
            if (product is null)
            {
                result.Status = ResultStatusEnum.NotFound;
                result.Message = _sharedlocalizer["ProductNotFound"];
                return result;
            }
            product.Deleted = false;
            _commandRepository.Update(product);
            await _commandRepository.SaveChangesAsync();
            return result;
        }

        public async Task<Result> Remove(int id)
        {
            var result = new Result();
            try
            {
                var product = await _queryRepository.Table<Ecommerce.Core.Domain.Product>()
                    .Include(x => x.ProductCategories)
                    .Include(x => x.ProductManufacturers)
                    .Include(x => x.ProductBundles)
                    .Include(x => x.ProductImages)
                    .Include(x => x.ProductAttributes)
                    .Include(x => x.ProductProductTags)
                    .Include(x => x.RelatedProduct1Navigation)
                    .Include(x => x.RelatedProduct2Navigation)
                    .Include(x => x.ProductVariants).ThenInclude(v => v.OrderItems)
                    .Include(x => x.ProductVariants).ThenInclude(v => v.ShoppingCartItems)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (product is null)
                {
                    result.Status = ResultStatusEnum.NotFound;
                    result.Message = _sharedlocalizer["ProductNotFound"];
                    return result;
                }

                if (product.ProductVariants.Any(v => v.OrderItems != null && v.OrderItems.Count > 0))
                {
                    result.Status = ResultStatusEnum.IsNotAllowed;
                    result.Message = _sharedlocalizer["ProductCannotDeleteHasOrders"];
                    return result;
                }

                foreach (var cartItem in product.ProductVariants.SelectMany(v => v.ShoppingCartItems).ToList())
                {
                    _commandRepository.Delete(cartItem);
                }

                foreach (var mapping in product.ProductCategories.ToList())
                    _commandRepository.Delete(mapping);
                foreach (var mapping in product.ProductManufacturers.ToList())
                    _commandRepository.Delete(mapping);
                foreach (var mapping in product.ProductBundles.ToList())
                    _commandRepository.Delete(mapping);
                foreach (var mapping in product.ProductImages.ToList())
                    _commandRepository.Delete(mapping);
                foreach (var mapping in product.ProductAttributes.ToList())
                    _commandRepository.Delete(mapping);
                foreach (var mapping in product.ProductProductTags.ToList())
                    _commandRepository.Delete(mapping);
                foreach (var mapping in product.RelatedProduct1Navigation.ToList())
                    _commandRepository.Delete(mapping);
                foreach (var mapping in product.RelatedProduct2Navigation.ToList())
                    _commandRepository.Delete(mapping);

                _commandRepository.Delete(product);
                await _commandRepository.SaveChangesAsync();
                return result;
            }
            catch (DbUpdateException e)
            {
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = _sharedlocalizer["ProductCannotDeleteReferenced"];
                result.Errors.Add(new Error(nameof(Remove), e.InnerException?.Message ?? e.Message));
                return result;
            }
            catch (Exception e)
            {
                result.Status = ResultStatusEnum.ExceptionThrowed;
                result.Message = e.Message;
                result.Errors.Add(new Error(nameof(Remove), e.Message));
                return result;
            }
        }
    }
}
