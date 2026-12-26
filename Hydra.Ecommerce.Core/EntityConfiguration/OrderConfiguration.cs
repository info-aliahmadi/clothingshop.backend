using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> entity)
        {
            entity.ToTable("Order", "Sale");

            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasIdentityOptions(startValue: 12345);

            entity.HasIndex(e => e.CreatedOnUtc, "IX_Order_CreatedOnUtc").IsDescending();

            entity.HasIndex(e => e.ShipmentId, "IX_Order_ShippingAddressId");

            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);
            entity.Property(e => e.CustomerIp).HasMaxLength(50);
            entity.Property(e => e.AddressSnapshot).HasMaxLength(1000);
            entity.Property(e => e.RecipientName).HasMaxLength(200);
            entity.Property(e => e.RecipientEmail).HasMaxLength(200);
            entity.Property(e => e.RecipientPhone).HasMaxLength(50);
            entity.Property(e => e.PayShippingNow).HasDefaultValue(true);
            entity.Property(e => e.ShippingTax).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.ShippingAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.ShippingAmountTax).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TaxAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.DiscountAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.FinalPrice).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.StoreCreditAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.GiftWrap).HasDefaultValue(false);
            entity.Property(e => e.GiftWrapAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.RefundedAmount).HasColumnType("decimal(18, 4)");

            // Current payment of the order (Order.PaymentId -> Payment.Id).
            // All attempts are mapped by Payment.OrderId in PaymentConfiguration.
            entity.HasOne(d => d.Payment).WithMany()
                .HasForeignKey(d => d.PaymentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_order_payment_payment_id");

            entity.HasOne(d => d.Address).WithMany(p => p.Orders)
            .HasForeignKey(d => d.AddressId)
            .HasConstraintName("FK_Order_Address");

            entity.HasOne(d => d.User).WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Order_User");


            entity.HasMany(d => d.OrderDiscounts).WithOne(p => p.Order).HasForeignKey(x => x.OrderId);

        }
    }
}
