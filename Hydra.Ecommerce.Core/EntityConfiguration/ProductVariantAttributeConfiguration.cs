using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class ProductVariantAttributeConfiguration : IEntityTypeConfiguration<ProductVariantAttribute>
    {
        public void Configure(EntityTypeBuilder<ProductVariantAttribute> entity)
        {
            entity.ToTable("ProductVariantAttribute", "Sale");

            entity.HasIndex(e => new { e.VariantId, e.AttributeId }, "IX_VariantAttribute_VariantId_AttributeId").IsUnique();

            entity.HasOne(d => d.Variant)
                .WithMany(v => v.VariantAttributes)
                .HasForeignKey(d => d.VariantId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Attribute)
                .WithMany(d=>d.VariantAttributes)
                .HasForeignKey(d => d.AttributeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasData(
                new ProductVariantAttribute { Id = 4000, VariantId = 2000, AttributeId = 2 },
                new ProductVariantAttribute { Id = 4001, VariantId = 2000, AttributeId = 13 },
                new ProductVariantAttribute { Id = 4002, VariantId = 2001, AttributeId = 8 },
                new ProductVariantAttribute { Id = 4003, VariantId = 2001, AttributeId = 12 },
                new ProductVariantAttribute { Id = 4004, VariantId = 2002, AttributeId = 4 },
                new ProductVariantAttribute { Id = 4005, VariantId = 2002, AttributeId = 13 },
                new ProductVariantAttribute { Id = 4006, VariantId = 2003, AttributeId = 5 },
                new ProductVariantAttribute { Id = 4007, VariantId = 2003, AttributeId = 14 }
            );
        }
    }
}
