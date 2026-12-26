using Hydra.Ecommerce.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Ecommerce.Core.EntityConfiguration
{
    public class StoreCreditAccountConfiguration : IEntityTypeConfiguration<StoreCreditAccount>
    {
        public void Configure(EntityTypeBuilder<StoreCreditAccount> entity)
        {
            entity.ToTable("StoreCreditAccount", "Sale");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.UserId, "IX_StoreCreditAccount_UserId").IsUnique();

            entity.Property(e => e.AvailableBalance).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.ReservedBalance).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.CreatedOnUtc).HasPrecision(6);
            entity.Property(e => e.UpdatedOnUtc).HasPrecision(6);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_StoreCreditAccount_User");
        }
    }
}
