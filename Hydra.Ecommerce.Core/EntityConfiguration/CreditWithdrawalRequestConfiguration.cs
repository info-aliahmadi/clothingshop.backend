using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class CreditWithdrawalRequestConfiguration : IEntityTypeConfiguration<CreditWithdrawalRequest>
    {
        public void Configure(EntityTypeBuilder<CreditWithdrawalRequest> entity)
        {
            entity.ToTable("CreditWithdrawalRequest", "Sale");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.UserId, "IX_CreditWithdrawalRequest_UserId");
            entity.HasIndex(e => e.Status, "IX_CreditWithdrawalRequest_Status");
            entity.HasIndex(e => e.CreatedOnUtc, "IX_CreditWithdrawalRequest_CreatedOnUtc").IsDescending();

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.AccountHolderName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.BankName).HasMaxLength(200);
            entity.Property(e => e.IbanOrCard).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CustomerNote).HasMaxLength(1000);
            entity.Property(e => e.AdminNote).HasMaxLength(1000);
            entity.Property(e => e.PayoutReference).HasMaxLength(200);
            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);
            entity.Property(e => e.ProcessedOnUtc).HasPrecision(6);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_CreditWithdrawalRequest_User");

            entity.HasOne(e => e.ProcessedByUser)
                .WithMany()
                .HasForeignKey(e => e.ProcessedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_CreditWithdrawalRequest_ProcessedBy");
        }
    }
}
