using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class OrderReturnRequestConfiguration : IEntityTypeConfiguration<OrderReturnRequest>
    {
        public void Configure(EntityTypeBuilder<OrderReturnRequest> entity)
        {
            entity.ToTable("OrderReturnRequest", "Sale");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.OrderId, "IX_OrderReturnRequest_OrderId");
            entity.HasIndex(e => e.UserId, "IX_OrderReturnRequest_UserId");
            entity.HasIndex(e => e.Status, "IX_OrderReturnRequest_Status");
            entity.HasIndex(e => e.CreatedOnUtc, "IX_OrderReturnRequest_CreatedOnUtc").IsDescending();

            entity.Property(e => e.Reason).HasMaxLength(500).IsRequired();
            entity.Property(e => e.CustomerNote).HasMaxLength(1000);
            entity.Property(e => e.AdminNote).HasMaxLength(1000);
            entity.Property(e => e.RequestedAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.ApprovedAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);
            entity.Property(e => e.ProcessedOnUtc).HasPrecision(6);

            entity.HasOne(e => e.Order)
                .WithMany()
                .HasForeignKey(e => e.OrderId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_OrderReturnRequest_Order");

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_OrderReturnRequest_User");

            entity.HasOne(e => e.ProcessedByUser)
                .WithMany()
                .HasForeignKey(e => e.ProcessedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_OrderReturnRequest_ProcessedBy");
        }
    }
}
