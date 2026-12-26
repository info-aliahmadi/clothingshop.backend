using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> entity)
        {
            entity.ToTable("Category", "Sale");

            entity.HasIndex(e => e.DisplayOrder);
            entity.HasIndex(e => e.ParentCategoryId);

            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.MetaDescription).HasMaxLength(300);
            entity.Property(e => e.MetaKeywords).HasMaxLength(250);
            entity.Property(e => e.MetaTitle).HasMaxLength(250);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(70);
            entity.Property(e => e.Key).IsRequired().HasMaxLength(70);
            entity.Property(e => e.UpdatedOnUtc).HasPrecision(6);

            entity.HasOne(d => d.ParentCategory).WithMany().HasForeignKey(d => d.ParentCategoryId);
            entity.HasOne(a => a.ImagePreview).WithMany().HasForeignKey(a => a.ImagePreviewId).IsRequired(false).OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(d => d.DiscountCategories).WithOne(p => p.Category).HasForeignKey(x => x.CategoryId);

            entity.HasData(
                new Category
                {
                    ParentCategoryId = null,
                    Id = 1,
                    DisplayOrder = 1,
                    Name = "لباس زنانه",
                    Key = "womens-clothing",
                    MetaDescription = "لباس زنانه برای همه occasions",
                    MetaKeywords = "لباس زنانه, لباس زنانه, دامن, تیشرت",
                    MetaTitle = "لباس زنانه",
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    Deleted = false,
                    ShowOnHomepage = true,
                    Description = "لباس زنانه",
                    Published = true,
                    Color = "#E91E63"
                },
                new Category
                {
                    ParentCategoryId = null,
                    Id = 2,
                    DisplayOrder = 2,
                    Name = "لباس مردانه",
                    Key = "mens-clothing",
                    MetaDescription = "لباس مردانه مدرن",
                    MetaKeywords = "لباس مردانه, شلوار, پیراهن, کت",
                    MetaTitle = "لباس مردانه",
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    Deleted = false,
                    ShowOnHomepage = true,
                    Description = "لباس مردانه",
                    Published = true,
                    Color = "#1565C0"
                },
                new Category
                {
                    ParentCategoryId = null,
                    Id = 3,
                    DisplayOrder = 3,
                    Name = "لباس کودکان",
                    Key = "kids-clothing",
                    MetaDescription = "لباس کودکان شیک",
                    MetaKeywords = "لباس کودکان, لباس بچه, لباس خردسال",
                    MetaTitle = "لباس کودکان",
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    Deleted = false,
                    ShowOnHomepage = true,
                    Description = "لباس کودکان",
                    Published = true,
                    Color = "#9C27B0"
                },
                new Category
                {
                    ParentCategoryId = null,
                    Id = 4,
                    DisplayOrder = 4,
                    Name = "کفش",
                    Key = "footwear",
                    MetaDescription = "کفش و ساندل",
                    MetaKeywords = "کفش, ساندل, بوت",
                    MetaTitle = "کفش",
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    Deleted = false,
                    ShowOnHomepage = true,
                    Description = "کفش",
                    Published = true,
                    Color = "#4CAF50"
                },
                new Category
                {
                    ParentCategoryId = null,
                    Id = 5,
                    DisplayOrder = 5,
                    Name = "لوازم جانبی",
                    Key = "accessories",
                    MetaDescription = "کلاه, روسری, کمربند",
                    MetaKeywords = "لوازم جانبی, کلاه, روسری",
                    MetaTitle = "لوازم جانبی",
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    Deleted = false,
                    ShowOnHomepage = true,
                    Description = "لوازم جانبی",
                    Published = true,
                    Color = "#FF9800"
                },
                new Category
                {
                    ParentCategoryId = null,
                    Id = 6,
                    DisplayOrder = 6,
                    Name = "لباس ورزشی",
                    Key = "activewear",
                    MetaDescription = "لباس ورزشی و تناسب اندام",
                    MetaKeywords = "لباس ورزشی, لباس ورزشی, لباس تمرین",
                    MetaTitle = "لباس ورزشی",
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    Deleted = false,
                    ShowOnHomepage = true,
                    Description = "لباس ورزشی",
                    Published = true,
                    Color = "#2196F3"
                }
            );
        }
    }
}
