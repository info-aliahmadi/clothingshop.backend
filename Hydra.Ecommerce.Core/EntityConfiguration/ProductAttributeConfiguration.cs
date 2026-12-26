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
                new ProductAttribute { Id = 1, DisplayOrder = 1, DisplayName = "قرمز", Key = "red", AttributeType = (int)AttributeType.Color },
                new ProductAttribute { Id = 2, DisplayOrder = 2, DisplayName = "آبی", Key = "blue", AttributeType = (int)AttributeType.Color },
                new ProductAttribute { Id = 3, DisplayOrder = 3, DisplayName = "مشکی", Key = "black", AttributeType = (int)AttributeType.Color },
                new ProductAttribute { Id = 4, DisplayOrder = 4, DisplayName = "سفید", Key = "white", AttributeType = (int)AttributeType.Color },
                new ProductAttribute { Id = 5, DisplayOrder = 5, DisplayName = "سرمه ای", Key = "navy", AttributeType = (int)AttributeType.Color },
                new ProductAttribute { Id = 6, DisplayOrder = 6, DisplayName = "خاکستری", Key = "gray", AttributeType = (int)AttributeType.Color },
                new ProductAttribute { Id = 7, DisplayOrder = 7, DisplayName = "بژ", Key = "beige", AttributeType = (int)AttributeType.Color },
                new ProductAttribute { Id = 8, DisplayOrder = 8, DisplayName = "صورتی", Key = "pink", AttributeType = (int)AttributeType.Color },
                new ProductAttribute { Id = 9, DisplayOrder = 9, DisplayName = "زرد", Key = "yellow", AttributeType = (int)AttributeType.Color },
                new ProductAttribute { Id = 10, DisplayOrder = 10, DisplayName = "سبز", Key = "green", AttributeType = (int)AttributeType.Color },

                // Sizes (clothing focused)
                new ProductAttribute { Id = 11, DisplayOrder = 11, DisplayName = "XS", Key = "xs", AttributeType = (int)AttributeType.Size },
                new ProductAttribute { Id = 12, DisplayOrder = 12, DisplayName = "S", Key = "s", AttributeType = (int)AttributeType.Size },
                new ProductAttribute { Id = 13, DisplayOrder = 13, DisplayName = "M", Key = "m", AttributeType = (int)AttributeType.Size },
                new ProductAttribute { Id = 14, DisplayOrder = 14, DisplayName = "L", Key = "l", AttributeType = (int)AttributeType.Size },
                new ProductAttribute { Id = 15, DisplayOrder = 15, DisplayName = "XL", Key = "xl", AttributeType = (int)AttributeType.Size },
                new ProductAttribute { Id = 16, DisplayOrder = 16, DisplayName = "2XL", Key = "2xl", AttributeType = (int)AttributeType.Size },
                new ProductAttribute { Id = 17, DisplayOrder = 17, DisplayName = "3XL", Key = "3xl", AttributeType = (int)AttributeType.Size },

                // Styles
                new ProductAttribute { Id = 18, DisplayOrder = 18, DisplayName = "غیررسمی", Key = "casual", AttributeType = (int)AttributeType.Style },
                new ProductAttribute { Id = 19, DisplayOrder = 19, DisplayName = "رسمی", Key = "formal", AttributeType = (int)AttributeType.Style },
                new ProductAttribute { Id = 20, DisplayOrder = 20, DisplayName = "ورزشی", Key = "sporty", AttributeType = (int)AttributeType.Style },
                new ProductAttribute { Id = 21, DisplayOrder = 21, DisplayName = "وینتیج", Key = "vintage", AttributeType = (int)AttributeType.Style },
                new ProductAttribute { Id = 22, DisplayOrder = 22, DisplayName = "بوهمی", Key = "bohemian", AttributeType = (int)AttributeType.Style },

                // Material
                new ProductAttribute { Id = 23, DisplayOrder = 23, DisplayName = "پنبه", Key = "cotton", AttributeType = (int)AttributeType.Material },
                new ProductAttribute { Id = 24, DisplayOrder = 24, DisplayName = "جین", Key = "denim", AttributeType = (int)AttributeType.Material },
                new ProductAttribute { Id = 25, DisplayOrder = 25, DisplayName = "چرم", Key = "leather", AttributeType = (int)AttributeType.Material },
                new ProductAttribute { Id = 26, DisplayOrder = 26, DisplayName = "ابریشم", Key = "silk", AttributeType = (int)AttributeType.Material },
                new ProductAttribute { Id = 27, DisplayOrder = 27, DisplayName = "پشم", Key = "wool", AttributeType = (int)AttributeType.Material },
                new ProductAttribute { Id = 28, DisplayOrder = 28, DisplayName = "پلی استر", Key = "polyester", AttributeType = (int)AttributeType.Material },
                new ProductAttribute { Id = 29, DisplayOrder = 29, DisplayName = "کتان", Key = "linen", AttributeType = (int)AttributeType.Material },

                // Occasion
                new ProductAttribute { Id = 30, DisplayOrder = 30, DisplayName = "روزمره", Key = "occasion-casual", AttributeType = (int)AttributeType.Occasion },
                new ProductAttribute { Id = 31, DisplayOrder = 31, DisplayName = "رسمی", Key = "occasion-formal", AttributeType = (int)AttributeType.Occasion },
                new ProductAttribute { Id = 32, DisplayOrder = 32, DisplayName = "مهمانی", Key = "occasion-party", AttributeType = (int)AttributeType.Occasion },
                new ProductAttribute { Id = 33, DisplayOrder = 33, DisplayName = "اداری", Key = "occasion-work", AttributeType = (int)AttributeType.Occasion },

                // Gender
                new ProductAttribute { Id = 34, DisplayOrder = 34, DisplayName = "مردان", Key = "gender-men", AttributeType = (int)AttributeType.Gender },
                new ProductAttribute { Id = 35, DisplayOrder = 35, DisplayName = "زنان", Key = "gender-women", AttributeType = (int)AttributeType.Gender },
                new ProductAttribute { Id = 36, DisplayOrder = 36, DisplayName = "همه پسرانه", Key = "gender-unisex", AttributeType = (int)AttributeType.Gender }
            );
        }
    }
}
