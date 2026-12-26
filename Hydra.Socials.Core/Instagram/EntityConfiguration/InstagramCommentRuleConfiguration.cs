using Hydra.Socials.Core.Instagram.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Socials.Core.Instagram.EntityConfiguration
{
    public class InstagramCommentRuleConfiguration : IEntityTypeConfiguration<InstagramCommentRule>
    {
        public void Configure(EntityTypeBuilder<InstagramCommentRule> entity)
        {
            entity.ToTable(nameof(InstagramCommentRule), "Socials");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name).IsRequired().HasMaxLength(128);
            entity.Property(e => e.Keyword).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ReplyTemplate).HasMaxLength(1000);

            entity.HasIndex(e => new { e.ConnectionId, e.IsActive, e.Priority });

            entity.HasOne(e => e.Connection)
                .WithMany()
                .HasForeignKey(e => e.ConnectionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
