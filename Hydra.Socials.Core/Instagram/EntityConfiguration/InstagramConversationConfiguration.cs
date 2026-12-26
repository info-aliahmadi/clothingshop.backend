using Hydra.Socials.Core.Instagram.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Socials.Core.Instagram.EntityConfiguration
{
    public class InstagramConversationConfiguration : IEntityTypeConfiguration<InstagramConversation>
    {
        public void Configure(EntityTypeBuilder<InstagramConversation> entity)
        {
            entity.ToTable(nameof(InstagramConversation), "Socials");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.ParticipantIgSid).IsRequired().HasMaxLength(64);
            entity.Property(e => e.ParticipantUsername).HasMaxLength(128);
            entity.Property(e => e.ParticipantName).HasMaxLength(256);
            entity.Property(e => e.ParticipantProfilePictureUrl).HasMaxLength(1024);
            entity.Property(e => e.LastMessagePreview).HasMaxLength(500);

            entity.HasIndex(e => new { e.ConnectionId, e.ParticipantIgSid }).IsUnique();
            entity.HasIndex(e => e.LastMessageAtUtc);

            entity.HasOne(e => e.Connection)
                .WithMany(c => c.Conversations)
                .HasForeignKey(e => e.ConnectionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
