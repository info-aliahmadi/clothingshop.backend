using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class GiftCardConfiguration : IEntityTypeConfiguration<GiftCard>
    {
        public void Configure(EntityTypeBuilder<GiftCard> entity)
        {
            entity.ToTable("GiftCard", "Sale");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.Code, "IX_GiftCard_Code").IsUnique();
            entity.HasIndex(e => e.PurchasedByUserId, "IX_GiftCard_PurchasedByUserId");
            entity.HasIndex(e => e.PurchaseId, "IX_GiftCard_PurchaseId");
            entity.HasIndex(e => e.Status, "IX_GiftCard_Status");

            entity.Property(e => e.Code).IsRequired().HasMaxLength(32);
            entity.Property(e => e.InitialValue).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.RemainingValue).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.RecipientEmail).HasMaxLength(200);
            entity.Property(e => e.RecipientMessage).HasMaxLength(500);
            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);
            entity.Property(e => e.RedeemedOnUtc).HasPrecision(6);
            entity.Property(e => e.ExpiresOnUtc).HasPrecision(6);

            entity.HasOne(e => e.PurchasedByUser)
                .WithMany()
                .HasForeignKey(e => e.PurchasedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_GiftCard_Purchaser");

            entity.HasOne(e => e.RedeemedByUser)
                .WithMany()
                .HasForeignKey(e => e.RedeemedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_GiftCard_Redeemer");

            entity.HasOne(e => e.Purchase)
                .WithMany()
                .HasForeignKey(e => e.PurchaseId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_GiftCard_Purchase");
        }
    }
}
