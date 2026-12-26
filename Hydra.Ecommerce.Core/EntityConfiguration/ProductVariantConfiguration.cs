using Hydra.Ecommerce.Core.Domain;
using Hydra.Ecommerce.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
    {
        public void Configure(EntityTypeBuilder<ProductVariant> entity)
        {
            entity.ToTable("ProductVariant", "Sale");

            entity.HasIndex(e => e.SKU, "IX_Variant_SKU").IsUnique();
            entity.HasIndex(e => e.ProductId, "IX_Variant_ProductId");


            entity.Property(e => e.SKU)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.SellPrice)
                .HasColumnType("decimal(18,2)");

            entity.Property(e => e.OldSellPrice)
                .HasColumnType("decimal(18,2)");

            entity.HasOne(v => v.Product)
                .WithMany(x=>x.ProductVariants)
                .HasForeignKey(v => v.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(v => v.ProductInventory)
                .WithOne(i => i.Variant)
                .HasForeignKey<ProductInventory>(i => i.VariantId)
                .OnDelete(DeleteBehavior.Cascade);

            // Default variants for each seeded product
            entity.HasData(
                new ProductVariant { Id = 2000, ProductId = 1000, SKU = "CLOTH-1000-DF", SellPrice = 129.99m, OldSellPrice = 0m },
                new ProductVariant { Id = 2001, ProductId = 1001, SKU = "CLOTH-1001-DF", SellPrice = 299.99m, OldSellPrice = 399.99m },
                new ProductVariant { Id = 2002, ProductId = 1002, SKU = "CLOTH-1002-DF", SellPrice = 79.99m, OldSellPrice = 119.99m },
                new ProductVariant { Id = 2003, ProductId = 1003, SKU = "CLOTH-1003-DF", SellPrice = 149.99m, OldSellPrice = 189.99m }
            );
        }
    }
}
