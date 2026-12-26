using Hydra.Socials.Core.Instagram.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Socials.Core.Instagram.EntityConfiguration
{
    public class InstagramCommentConfiguration : IEntityTypeConfiguration<InstagramComment>
    {
        public void Configure(EntityTypeBuilder<InstagramComment> entity)
        {
            entity.ToTable(nameof(InstagramComment), "Socials");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.ExternalCommentId).IsRequired().HasMaxLength(64);
            entity.Property(e => e.MediaId).IsRequired().HasMaxLength(64);
            entity.Property(e => e.ParentCommentId).HasMaxLength(64);
            entity.Property(e => e.Text).HasMaxLength(2200);
            entity.Property(e => e.FromIgSid).HasMaxLength(64);
            entity.Property(e => e.FromUsername).HasMaxLength(128);

            entity.HasIndex(e => e.ExternalCommentId).IsUnique();
            entity.HasIndex(e => new { e.ConnectionId, e.MediaId, e.CommentedAtUtc });
            entity.HasIndex(e => e.CommentedAtUtc);

            entity.HasOne(e => e.Connection)
                .WithMany()
                .HasForeignKey(e => e.ConnectionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.MatchedRule)
                .WithMany()
                .HasForeignKey(e => e.MatchedRuleId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
