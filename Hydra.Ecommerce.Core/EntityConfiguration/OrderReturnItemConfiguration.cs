using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class OrderReturnItemConfiguration : IEntityTypeConfiguration<OrderReturnItem>
    {
        public void Configure(EntityTypeBuilder<OrderReturnItem> entity)
        {
            entity.ToTable("OrderReturnItem", "Sale");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.OrderReturnRequestId, "IX_OrderReturnItem_ReturnId");
            entity.HasIndex(e => e.OrderItemId, "IX_OrderReturnItem_OrderItemId");

            entity.Property(e => e.UnitRefundAmount).HasColumnType("decimal(18, 4)");

            entity.HasOne(e => e.OrderReturnRequest)
                .WithMany(r => r.Items)
                .HasForeignKey(e => e.OrderReturnRequestId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_OrderReturnItem_Return");

            entity.HasOne(e => e.OrderItem)
                .WithMany()
                .HasForeignKey(e => e.OrderItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_OrderReturnItem_OrderItem");
        }
    }
}
