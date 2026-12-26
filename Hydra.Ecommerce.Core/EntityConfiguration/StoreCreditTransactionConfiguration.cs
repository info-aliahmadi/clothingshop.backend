using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class StoreCreditTransactionConfiguration : IEntityTypeConfiguration<StoreCreditTransaction>
    {
        public void Configure(EntityTypeBuilder<StoreCreditTransaction> entity)
        {
            entity.ToTable("StoreCreditTransaction", "Sale");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.StoreCreditAccountId, "IX_StoreCreditTransaction_AccountId");
            entity.HasIndex(e => e.GiftCardId, "IX_StoreCreditTransaction_GiftCardId");
            entity.HasIndex(e => e.CreditTopUpId, "IX_StoreCreditTransaction_CreditTopUpId");
            entity.HasIndex(e => e.OrderId, "IX_StoreCreditTransaction_OrderId");
            entity.HasIndex(e => e.OrderReturnRequestId, "IX_StoreCreditTransaction_ReturnId");
            entity.HasIndex(e => e.CreditWithdrawalRequestId, "IX_StoreCreditTransaction_WithdrawalId");
            entity.HasIndex(e => e.CreatedOnUtc, "IX_StoreCreditTransaction_CreatedOnUtc").IsDescending();

            // One redeem ledger row per gift card.
            entity.HasIndex(e => e.GiftCardId, "IX_StoreCreditTransaction_GiftCardRedeem_Unique")
                .IsUnique()
                .HasFilter("gift_card_id IS NOT NULL AND transaction_type = 2");

            // One return-credit ledger row per return request.
            entity.HasIndex(e => e.OrderReturnRequestId, "IX_StoreCreditTransaction_ReturnCredit_Unique")
                .IsUnique()
                .HasFilter("order_return_request_id IS NOT NULL AND transaction_type = 3");

            entity.Property(e => e.Amount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.AvailableBalanceAfter).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.ReservedBalanceAfter).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Reference).HasMaxLength(200);
            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);

            entity.HasOne(e => e.StoreCreditAccount)
                .WithMany(a => a.Transactions)
                .HasForeignKey(e => e.StoreCreditAccountId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_StoreCreditTransaction_Account");

            entity.HasOne(e => e.GiftCard)
                .WithMany()
                .HasForeignKey(e => e.GiftCardId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_StoreCreditTransaction_GiftCard");

            entity.HasOne(e => e.CreditTopUp)
                .WithMany()
                .HasForeignKey(e => e.CreditTopUpId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_StoreCreditTransaction_CreditTopUp");

            entity.HasOne(e => e.Order)
                .WithMany()
                .HasForeignKey(e => e.OrderId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_StoreCreditTransaction_Order");

            entity.HasOne(e => e.OrderReturnRequest)
                .WithMany()
                .HasForeignKey(e => e.OrderReturnRequestId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_StoreCreditTransaction_Return");

            entity.HasOne(e => e.CreditWithdrawalRequest)
                .WithMany()
                .HasForeignKey(e => e.CreditWithdrawalRequestId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_StoreCreditTransaction_Withdrawal");
        }
    }
}
