using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class AbandonedCartReminderConfiguration : IEntityTypeConfiguration<AbandonedCartReminder>
    {
        public void Configure(EntityTypeBuilder<AbandonedCartReminder> entity)
        {
            entity.ToTable("AbandonedCartReminder", "Sale");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.UserId, "IX_AbandonedCartReminder_UserId").IsUnique();
            entity.HasIndex(e => e.LastSentOnUtc, "IX_AbandonedCartReminder_LastSentOnUtc");

            entity.Property(e => e.LastCartUpdatedOnUtc).HasPrecision(6);
            entity.Property(e => e.LastSentOnUtc).HasPrecision(6);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_AbandonedCartReminder_User");
        }
    }
}
