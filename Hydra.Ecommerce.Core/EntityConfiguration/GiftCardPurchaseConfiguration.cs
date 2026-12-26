using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class GiftCardPurchaseConfiguration : IEntityTypeConfiguration<GiftCardPurchase>
    {
        public void Configure(EntityTypeBuilder<GiftCardPurchase> entity)
        {
            entity.ToTable("GiftCardPurchase", "Sale");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.UserId, "IX_GiftCardPurchase_UserId");
            entity.HasIndex(e => e.PaymentStatusId, "IX_GiftCardPurchase_PaymentStatus");
            entity.HasIndex(e => e.PaymentId, "IX_GiftCardPurchase_PaymentId");

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.RecipientEmail).HasMaxLength(200);
            entity.Property(e => e.RecipientMessage).HasMaxLength(500);
            entity.Property(e => e.CustomerIp).HasMaxLength(50);
            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);
            entity.Property(e => e.PaymentDateUtc).HasPrecision(6);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_GiftCardPurchase_User");

            entity.HasOne(e => e.IssuedGiftCard)
                .WithMany()
                .HasForeignKey(e => e.IssuedGiftCardId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_GiftCardPurchase_IssuedGiftCard");

            entity.HasOne(e => e.Payment)
                .WithMany()
                .HasForeignKey(e => e.PaymentId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false)
                .HasConstraintName("FK_GiftCardPurchase_Payment");
        }
    }
}
