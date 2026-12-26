using Hydra.Kernel;
using Hydra.Kernel.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class ProductConfiguration : IEntityTypeConfiguration<Domain.Product>
    {
        public void Configure(EntityTypeBuilder<Domain.Product> entity)
        {
            entity.ToTable("Product", "Sale");

            entity.HasIndex(e => new { e.Published, e.Deleted, e.Id }, "IX_Product_Deleted_and_Published");
            entity.HasIndex(e => e.Name, "IX_Product_Name").IsUnique();
            entity.HasIndex(e => e.SKU, "IX_Product_SKU").IsUnique();
            entity.HasIndex(e => e.Slug, "IX_Product_Slug").IsUnique();

            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.SKU).IsRequired().HasMaxLength(70);
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(100);
            entity.Property(e => e.AdminComment).HasMaxLength(300);
            entity.Property(e => e.AvailableEndDateTimeUtc).HasPrecision(6);
            entity.Property(e => e.AvailableStartDateTimeUtc).HasPrecision(6);
            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);
            entity.Property(e => e.UpdatedOnUtc).HasPrecision(6);
            entity.Property(e => e.MarkAsNewEndDateTimeUtc).HasPrecision(6);
            entity.Property(e => e.MarkAsNewStartDateTimeUtc).HasPrecision(6);
            entity.Property(e => e.MetaDescription).HasMaxLength(300);
            entity.Property(e => e.MetaKeywords).HasMaxLength(300);
            entity.Property(e => e.MetaTitle).HasMaxLength(100);
            entity.Property(e => e.ShortDescription).HasMaxLength(300);

            entity.HasOne(d => d.TaxCategory).WithMany(p => p.Products).HasForeignKey(d => d.TaxCategoryId).OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Product_TaxCategory");
            entity.HasOne(d => d.ImagePreview).WithMany().HasForeignKey(d => d.ImagePreviewId).IsRequired(false).OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_Product_ImagePreview");

            entity.HasData(
                new Domain.Product
                {
                    Id = 1000,
                    SKU = "CLOTH-1000",
                    Slug = "denim-jacket",
                    Name = "کت جین کلاسیک",
                    MetaKeywords = "جین, کت, غیررسمی",
                    MetaTitle = "کت جین کلاسیک",
                    ShortDescription = "کت جین آبی کلاسیک",
                    FullDescription = "کت جین با کیفیت بالا با برش کلاسیک. عالی برای لایه بندی.",
                    MetaDescription = "کت جین آبی کلاسیک",
                    TaxCategoryId = 1,
                    MinStockQuantity = 0,
                    NotifyAdminForQuantityBelow = false,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = 1000,
                    DisplayOrder = 1,
                    AllowCustomerReviews = true,
                    HasDiscountsApplied = false,
                    MarkAsNew = false,
                    NotReturnable = false,
                    AllowedQuantities = false,
                    IsTaxExempt = false,
                    ShowOnHomepage = true,
                    IsFreeShipping = false,
                    DisplayStockQuantity = false,
                    DisableBuyButton = false,
                    DisableWishlistButton = false,
                    AvailableForPreOrder = false,
                    CallForPrice = false,
                    Published = true,
                    Deleted = false,
                    CreateUserId = null,
                    ImagePreviewId = null,
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    UpdateUserId = null,
                    AvailableStartDateTimeUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    DeliveryDateType = Enums.DeliveryDateType.ThreeDays,
                    CurrencyType = DefaultSetting.DEFAULT_CURRENCY,
                    MeasureType = DefaultSetting.DEFAULT_MEASURE
                },
                new Domain.Product
                {
                    Id = 1001,
                    SKU = "CLOTH-1001",
                    Slug = "summer-floral-dress",
                    Name = "لباس تابستانی گلدار",
                    MetaKeywords = "لباس, تابستانه, گلدار",
                    MetaTitle = "لباس تابستانی گلدار",
                    ShortDescription = "لباس تابستانی سبک با طرح گل",
                    FullDescription = "لباس تابستانی با دامن پاف دار و طرح گل زیبا.",
                    MetaDescription = "لباس تابستانی گلدار",
                    TaxCategoryId = 1,
                    MinStockQuantity = 0,
                    NotifyAdminForQuantityBelow = false,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = 1000,
                    DisplayOrder = 2,
                    AllowCustomerReviews = true,
                    HasDiscountsApplied = false,
                    MarkAsNew = true,
                    NotReturnable = false,
                    AllowedQuantities = false,
                    IsTaxExempt = false,
                    ShowOnHomepage = true,
                    IsFreeShipping = false,
                    DisplayStockQuantity = false,
                    DisableBuyButton = false,
                    DisableWishlistButton = false,
                    AvailableForPreOrder = false,
                    CallForPrice = false,
                    Published = true,
                    Deleted = false,
                    CreateUserId = null,
                    ImagePreviewId = null,
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    UpdateUserId = null,
                    AvailableStartDateTimeUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    DeliveryDateType = Enums.DeliveryDateType.ThreeDays,
                    CurrencyType = DefaultSetting.DEFAULT_CURRENCY,
                    MeasureType = DefaultSetting.DEFAULT_MEASURE
                },
                // Add more clothing products in Farsi...
                new Domain.Product
                {
                    Id = 1002,
                    SKU = "CLOTH-1002",
                    Slug = "casual-shirt",
                    Name = "تیشرت غیررسمی",
                    MetaKeywords = "تیشرت, غیررسمی, تابستانه",
                    MetaTitle = "تیشرت غیررسمی",
                    ShortDescription = "تیشرت راحتی",
                    FullDescription = "تیشرت نخی نرم و راحت",
                    MetaDescription = "تیشرت غیررسمی",
                    TaxCategoryId = 1,
                    MinStockQuantity = 0,
                    NotifyAdminForQuantityBelow = false,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = 1000,
                    DisplayOrder = 3,
                    AllowCustomerReviews = true,
                    HasDiscountsApplied = false,
                    MarkAsNew = false,
                    NotReturnable = false,
                    AllowedQuantities = false,
                    IsTaxExempt = false,
                    ShowOnHomepage = true,
                    IsFreeShipping = false,
                    DisplayStockQuantity = false,
                    DisableBuyButton = false,
                    DisableWishlistButton = false,
                    AvailableForPreOrder = false,
                    CallForPrice = false,
                    Published = true,
                    Deleted = false,
                    CreateUserId = null,
                    ImagePreviewId = null,
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    UpdateUserId = null,
                    AvailableStartDateTimeUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    DeliveryDateType = Enums.DeliveryDateType.ThreeDays,
                    CurrencyType = DefaultSetting.DEFAULT_CURRENCY,
                    MeasureType = DefaultSetting.DEFAULT_MEASURE
                },
                new Domain.Product
                {
                    Id = 1003,
                    SKU = "CLOTH-1003",
                    Slug = "women-s-jeans",
                    Name = "شلوار جین زنانه",
                    MetaKeywords = "شلوار, جین, زنانه",
                    MetaTitle = "شلوار جین زنانه",
                    ShortDescription = "شلوار جین باکیفیت",
                    FullDescription = "شلوار جین مردانه با برش تنگ",
                    MetaDescription = "شلوار جین زنانه",
                    TaxCategoryId = 1,
                    MinStockQuantity = 0,
                    NotifyAdminForQuantityBelow = false,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = 1000,
                    DisplayOrder = 4,
                    AllowCustomerReviews = true,
                    HasDiscountsApplied = false,
                    MarkAsNew = true,
                    NotReturnable = false,
                    AllowedQuantities = false,
                    IsTaxExempt = false,
                    ShowOnHomepage = true,
                    IsFreeShipping = false,
                    DisplayStockQuantity = false,
                    DisableBuyButton = false,
                    DisableWishlistButton = false,
                    AvailableForPreOrder = false,
                    CallForPrice = false,
                    Published = true,
                    Deleted = false,
                    CreateUserId = null,
                    ImagePreviewId = null,
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    UpdateUserId = null,
                    AvailableStartDateTimeUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    DeliveryDateType = Enums.DeliveryDateType.ThreeDays,
                    CurrencyType = DefaultSetting.DEFAULT_CURRENCY,
                    MeasureType = DefaultSetting.DEFAULT_MEASURE
                }
            );
        }
    }
}
