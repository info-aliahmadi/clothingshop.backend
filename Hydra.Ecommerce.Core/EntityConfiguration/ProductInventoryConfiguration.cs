using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class ProductInventoryConfiguration : IEntityTypeConfiguration<ProductInventory>
    {
        public void Configure(EntityTypeBuilder<ProductInventory> entity)
        {
            entity.HasKey(e => e.Id);

            entity.ToTable("ProductInventory", "Sale");

            entity.HasIndex(e => e.VariantId, "IX_Inventory_VariantId").IsUnique();

            entity.Property(e => e.StockQuantity)
                .HasColumnType("decimal(18,3)");

            entity.Property(e => e.ReservedQuantity)
                .HasColumnType("decimal(18,3)");

            entity.HasOne(d => d.Variant)
                .WithOne(v => v.ProductInventory)
                .HasForeignKey<ProductInventory>(d => d.VariantId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(a => a.InventoryTransactions)
               .WithOne(x => x.ProductInventory)
               .HasForeignKey(a => a.ProductInventoryId)
               .OnDelete(DeleteBehavior.SetNull);

            var created = DateTime.SpecifyKind(DateTime.Parse("2026-04-23"), DateTimeKind.Utc);

            entity.HasData(
                new ProductInventory { Id = 3000, VariantId = 2000, StockQuantity = 45, ReservedQuantity = 0, CreatedDatetime = created },
                new ProductInventory { Id = 3001, VariantId = 2001, StockQuantity = 32, ReservedQuantity = 0, CreatedDatetime = created },
                new ProductInventory { Id = 3002, VariantId = 2002, StockQuantity = 78, ReservedQuantity = 0, CreatedDatetime = created },
                new ProductInventory { Id = 3003, VariantId = 2003, StockQuantity = 23, ReservedQuantity = 0, CreatedDatetime = created }
            );
        }
    }
}
