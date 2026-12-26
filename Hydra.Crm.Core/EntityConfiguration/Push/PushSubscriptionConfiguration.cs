using Hydra.Crm.Core.Domain.Push;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Crm.Core.EntityConfiguration.Push
{
    public class PushSubscriptionConfiguration : IEntityTypeConfiguration<PushSubscription>
    {
        public void Configure(EntityTypeBuilder<PushSubscription> builder)
        {
            builder.ToTable("PushSubscription", "Crm");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Endpoint).IsRequired().HasMaxLength(2048);
            builder.Property(x => x.P256dh).IsRequired().HasMaxLength(256);
            builder.Property(x => x.Auth).IsRequired().HasMaxLength(256);
            builder.Property(x => x.Client).HasMaxLength(50);
            builder.HasIndex(x => x.Endpoint).IsUnique();
            builder.HasIndex(x => x.UserId);
            builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        }
    }
}
