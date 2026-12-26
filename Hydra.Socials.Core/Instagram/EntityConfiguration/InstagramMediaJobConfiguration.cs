using Hydra.Socials.Core.Instagram.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Socials.Core.Instagram.EntityConfiguration
{
    public class InstagramMediaJobConfiguration : IEntityTypeConfiguration<InstagramMediaJob>
    {
        public void Configure(EntityTypeBuilder<InstagramMediaJob> entity)
        {
            entity.ToTable(nameof(InstagramMediaJob), "Socials");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Caption).HasMaxLength(2200);
            entity.Property(e => e.FileIdsJson).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.ContainerId).HasMaxLength(64);
            entity.Property(e => e.PublishedMediaId).HasMaxLength(64);
            entity.Property(e => e.Permalink).HasMaxLength(1024);
            entity.Property(e => e.ErrorMessage).HasMaxLength(2000);
            entity.Property(e => e.HangfireJobId).HasMaxLength(64);

            entity.HasIndex(e => new { e.Status, e.ScheduledAtUtc });
            entity.HasIndex(e => e.CreatedAtUtc);

            entity.HasOne(e => e.Connection)
                .WithMany()
                .HasForeignKey(e => e.ConnectionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
