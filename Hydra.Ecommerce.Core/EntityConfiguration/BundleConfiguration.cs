using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class BundleConfiguration : IEntityTypeConfiguration<Bundle>
    {
        public void Configure(EntityTypeBuilder<Bundle> entity)
        {
            entity.ToTable("Bundle", "Sale");

            entity.HasIndex(e => e.Name).IsUnique();
            entity.HasIndex(e => e.DisplayOrder);

            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(300);
            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);

            entity.HasData(
                new Bundle
                {
                    Id = 1,
                    DisplayOrder = 1,
                    Name = "بسته بندی وسایل تابستانه",
                    Description = "همه وسایل تابستانه مورد نیاز",
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    ShowOnHomepage = true
                },
                new Bundle
                {
                    Id = 2,
                    DisplayOrder = 2,
                    Name = "بسته بندی روزانه غیررسمی",
                    Description = "عالی برای استفاده روزانه و آخر هفته",
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    ShowOnHomepage = true
                },
                new Bundle
                {
                    Id = 3,
                    DisplayOrder = 3,
                    Name = "بسته بندی زمستانی گرم",
                    Description = "لایه های گرم برای فصل سرد",
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    ShowOnHomepage = true
                },
                new Bundle
                {
                    Id = 4,
                    DisplayOrder = 4,
                    Name = "بسته بندی ماجراجویی کودکان",
                    Description = "سرگرم کننده و کاربردی برای کوچولوها",
                    CreatedOnUtc = DateTime.SpecifyKind(DateTime.Parse("2026-4-23"), DateTimeKind.Utc),
                    ShowOnHomepage = true
                }
            );
        }
    }
}
