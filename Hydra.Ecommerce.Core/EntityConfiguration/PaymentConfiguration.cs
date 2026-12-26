using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> entity)
        {
            entity.HasKey(e => e.Id).HasName("PK_RecurringPayment");

            entity.ToTable("Payment", "Sale");

            entity.HasIndex(e => e.OrderId, "IX_RecurringPayment_InitialOrderId");
            entity.HasIndex(e => e.UserId, "IX_Payment_UserId");
            entity.HasIndex(e => e.Purpose, "IX_Payment_Purpose");
            entity.HasIndex(e => e.CreditTopUpId, "IX_Payment_CreditTopUpId");
            entity.HasIndex(e => e.GiftCardPurchaseId, "IX_Payment_GiftCardPurchaseId");
            entity.HasIndex(e => e.TransactionTrackingCode, "IX_Payment_Authority")
                .IsUnique()
                .HasFilter("\"transaction_tracking_code\" IS NOT NULL AND \"transaction_tracking_code\" <> ''");

            entity.Property(e => e.CardCvv2).HasMaxLength(20);
            entity.Property(e => e.CardExpirationMonth).HasMaxLength(10);
            entity.Property(e => e.CardExpirationYear).HasMaxLength(10);
            entity.Property(e => e.CardName).HasMaxLength(50);
            entity.Property(e => e.CardNumber).HasMaxLength(100);
            entity.Property(e => e.CardType).HasMaxLength(50);
            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);
            entity.Property(e => e.MaskedCreditCardNumber).HasMaxLength(100);
            entity.Property(e => e.PaymentDateUtc).HasPrecision(6);
            entity.Property(e => e.PaymentTrackingCode).HasMaxLength(200);
            entity.Property(e => e.TransactionTrackingCode).HasMaxLength(200);

            entity.HasOne(d => d.User)
                .WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Payment_User");

            entity.HasOne(d => d.Order).WithMany(p => p.Payments)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false)
                .HasConstraintName("FK_Payment_Order");

            entity.HasOne(d => d.CreditTopUp)
                .WithMany()
                .HasForeignKey(d => d.CreditTopUpId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false)
                .HasConstraintName("FK_Payment_CreditTopUp");

            entity.HasOne(d => d.GiftCardPurchase)
                .WithMany()
                .HasForeignKey(d => d.GiftCardPurchaseId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false)
                .HasConstraintName("FK_Payment_GiftCardPurchase");
        }
    }
}
