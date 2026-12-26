using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class CreditTopUpConfiguration : IEntityTypeConfiguration<CreditTopUp>
    {
        public void Configure(EntityTypeBuilder<CreditTopUp> entity)
        {
            entity.ToTable("CreditTopUp", "Sale");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.UserId, "IX_CreditTopUp_UserId");
            entity.HasIndex(e => e.PaymentStatusId, "IX_CreditTopUp_PaymentStatus");
            entity.HasIndex(e => e.PaymentId, "IX_CreditTopUp_PaymentId");

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CustomerIp).HasMaxLength(50);
            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);
            entity.Property(e => e.PaymentDateUtc).HasPrecision(6);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_CreditTopUp_User");

            entity.HasOne(e => e.Payment)
                .WithMany()
                .HasForeignKey(e => e.PaymentId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false)
                .HasConstraintName("FK_CreditTopUp_Payment");
        }
    }
}
