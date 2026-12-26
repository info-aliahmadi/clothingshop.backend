using Hydra.Crm.Core.Domain.Notification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Crm.Core.EntityConfiguration.Notification
{
    public class NotificationActivityConfiguration : IEntityTypeConfiguration<NotificationActivity>
    {
        public void Configure(EntityTypeBuilder<NotificationActivity> builder)
        {
            builder.ToTable("NotificationActivity", "Crm");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Audience).IsRequired().HasMaxLength(20);
            builder.Property(x => x.EventType).IsRequired().HasMaxLength(64);
            builder.Property(x => x.Title).IsRequired().HasMaxLength(256);
            builder.Property(x => x.Message).IsRequired().HasMaxLength(2000);
            builder.Property(x => x.RelatedEntityType).HasMaxLength(64);
            builder.HasIndex(x => x.CreatedOnUtc);
            builder.HasIndex(x => new { x.Audience, x.CreatedOnUtc });
            builder.HasIndex(x => new { x.UserId, x.CreatedOnUtc });
        }
    }
}
