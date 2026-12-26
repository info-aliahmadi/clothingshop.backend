using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class ProductAttributeConfiguration : IEntityTypeConfiguration<Domain.ProductAttribute>
    {
        public void Configure(EntityTypeBuilder<Domain.ProductAttribute> entity)
        {
            entity.ToTable("ProductAttribute", "Sale");

            entity.HasIndex(e => e.Key, "IX_Attribute_Key").IsUnique();
            entity.HasIndex(e => e.DisplayOrder, "IX_Attribute_DisplayOrder");
            entity.HasIndex(e => e.AttributeType, "IX_Attribute_AttributeType");

            entity.Property(e => e.DisplayName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Key).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(300);

            entity.HasOne(a => a.ImagePreview).WithMany().HasForeignKey(a => a.ImagePreviewId).IsRequired(false).OnDelete(DeleteBehavior.SetNull);
            entity.HasMany(a => a.VariantAttributes).WithOne(x => x.Attribute).HasForeignKey(a => a.AttributeId).OnDelete(DeleteBehavior.Cascade);

            entity.HasData(
                // Colors
                new ProductAttribute { Id = 1, DisplayOrder = 1, DisplayName = "قرمز", Key = "red", AttributeType = AttributeType.Color },
                new ProductAttribute { Id = 2, DisplayOrder = 2, DisplayName = "آبی", Key = "blue", AttributeType = AttributeType.Color },
                new ProductAttribute { Id = 3, DisplayOrder = 3, DisplayName = "مشکی", Key = "black", AttributeType = AttributeType.Color },
                new ProductAttribute { Id = 4, DisplayOrder = 4, DisplayName = "سفید", Key = "white", AttributeType = AttributeType.Color },
                new ProductAttribute { Id = 5, DisplayOrder = 5, DisplayName = "سرمه ای", Key = "navy", AttributeType = AttributeType.Color },
                new ProductAttribute { Id = 6, DisplayOrder = 6, DisplayName = "خاکستری", Key = "gray", AttributeType = AttributeType.Color },
                new ProductAttribute { Id = 7, DisplayOrder = 7, DisplayName = "بژ", Key = "beige", AttributeType = AttributeType.Color },
                new ProductAttribute { Id = 8, DisplayOrder = 8, DisplayName = "صورتی", Key = "pink", AttributeType = AttributeType.Color },
                new ProductAttribute { Id = 9, DisplayOrder = 9, DisplayName = "زرد", Key = "yellow", AttributeType = AttributeType.Color },
                new ProductAttribute { Id = 10, DisplayOrder = 10, DisplayName = "سبز", Key = "green", AttributeType = AttributeType.Color },

                // Sizes (clothing focused)
                new ProductAttribute { Id = 11, DisplayOrder = 11, DisplayName = "XS", Key = "xs", AttributeType = AttributeType.Size },
                new ProductAttribute { Id = 12, DisplayOrder = 12, DisplayName = "S", Key = "s", AttributeType = AttributeType.Size },
                new ProductAttribute { Id = 13, DisplayOrder = 13, DisplayName = "M", Key = "m", AttributeType = AttributeType.Size },
                new ProductAttribute { Id = 14, DisplayOrder = 14, DisplayName = "L", Key = "l", AttributeType = AttributeType.Size },
                new ProductAttribute { Id = 15, DisplayOrder = 15, DisplayName = "XL", Key = "xl", AttributeType = AttributeType.Size },
                new ProductAttribute { Id = 16, DisplayOrder = 16, DisplayName = "2XL", Key = "2xl", AttributeType = AttributeType.Size },
                new ProductAttribute { Id = 17, DisplayOrder = 17, DisplayName = "3XL", Key = "3xl", AttributeType = AttributeType.Size },

                // Styles
                new ProductAttribute { Id = 18, DisplayOrder = 18, DisplayName = "غیررسمی", Key = "casual", AttributeType = AttributeType.Style },
                new ProductAttribute { Id = 19, DisplayOrder = 19, DisplayName = "رسمی", Key = "formal", AttributeType = AttributeType.Style },
                new ProductAttribute { Id = 20, DisplayOrder = 20, DisplayName = "ورزشی", Key = "sporty", AttributeType = AttributeType.Style },
                new ProductAttribute { Id = 21, DisplayOrder = 21, DisplayName = "وینتیج", Key = "vintage", AttributeType = AttributeType.Style },
                new ProductAttribute { Id = 22, DisplayOrder = 22, DisplayName = "بوهمی", Key = "bohemian", AttributeType = AttributeType.Style },

                // Material
                new ProductAttribute { Id = 23, DisplayOrder = 23, DisplayName = "پنبه", Key = "cotton", AttributeType = AttributeType.Material },
                new ProductAttribute { Id = 24, DisplayOrder = 24, DisplayName = "جین", Key = "denim", AttributeType = AttributeType.Material },
                new ProductAttribute { Id = 25, DisplayOrder = 25, DisplayName = "چرم", Key = "leather", AttributeType = AttributeType.Material },
                new ProductAttribute { Id = 26, DisplayOrder = 26, DisplayName = "ابریشم", Key = "silk", AttributeType = AttributeType.Material },
                new ProductAttribute { Id = 27, DisplayOrder = 27, DisplayName = "پشم", Key = "wool", AttributeType = AttributeType.Material },
                new ProductAttribute { Id = 28, DisplayOrder = 28, DisplayName = "پلی استر", Key = "polyester", AttributeType = AttributeType.Material },
                new ProductAttribute { Id = 29, DisplayOrder = 29, DisplayName = "کتان", Key = "linen", AttributeType = AttributeType.Material },

                // Occasion
                new ProductAttribute { Id = 30, DisplayOrder = 30, DisplayName = "روزمره", Key = "occasion-casual", AttributeType = AttributeType.Occasion },
                new ProductAttribute { Id = 31, DisplayOrder = 31, DisplayName = "رسمی", Key = "occasion-formal", AttributeType = AttributeType.Occasion },
                new ProductAttribute { Id = 32, DisplayOrder = 32, DisplayName = "مهمانی", Key = "occasion-party", AttributeType = AttributeType.Occasion },
                new ProductAttribute { Id = 33, DisplayOrder = 33, DisplayName = "اداری", Key = "occasion-work", AttributeType = AttributeType.Occasion },

                // Gender
                new ProductAttribute { Id = 34, DisplayOrder = 34, DisplayName = "مردان", Key = "gender-men", AttributeType = AttributeType.Gender },
                new ProductAttribute { Id = 35, DisplayOrder = 35, DisplayName = "زنان", Key = "gender-women", AttributeType = AttributeType.Gender },
                new ProductAttribute { Id = 36, DisplayOrder = 36, DisplayName = "همه پسرانه", Key = "gender-unisex", AttributeType = AttributeType.Gender }
            );
        }
    }
}
