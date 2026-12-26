using Hydra.Socials.Core.Instagram.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Socials.Core.Instagram.EntityConfiguration
{
    public class InstagramMessageConfiguration : IEntityTypeConfiguration<InstagramMessage>
    {
        public void Configure(EntityTypeBuilder<InstagramMessage> entity)
        {
            entity.ToTable(nameof(InstagramMessage), "Socials");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.ExternalMessageId).HasMaxLength(128);
            entity.Property(e => e.Text).HasMaxLength(4000);
            entity.Property(e => e.AttachmentType).HasMaxLength(64);
            entity.Property(e => e.AttachmentUrl).HasMaxLength(2048);

            entity.HasIndex(e => e.ExternalMessageId);
            entity.HasIndex(e => new { e.ConversationId, e.SentAtUtc });

            entity.HasOne(e => e.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(e => e.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
