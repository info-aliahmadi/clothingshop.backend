using Hydra.Socials.Core.Instagram.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Socials.Core.Instagram.EntityConfiguration
{
    public class InstagramConnectionConfiguration : IEntityTypeConfiguration<InstagramConnection>
    {
        public void Configure(EntityTypeBuilder<InstagramConnection> entity)
        {
            entity.ToTable(nameof(InstagramConnection), "Socials");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.InstagramUserId).IsRequired().HasMaxLength(64);
            entity.Property(e => e.Username).HasMaxLength(128);
            entity.Property(e => e.Name).HasMaxLength(256);
            entity.Property(e => e.ProfilePictureUrl).HasMaxLength(1024);
            entity.Property(e => e.FacebookPageId).HasMaxLength(64);
            entity.Property(e => e.FacebookPageName).HasMaxLength(256);
            entity.Property(e => e.EncryptedAccessToken).IsRequired().HasMaxLength(4000);
            entity.Property(e => e.EncryptedPageAccessToken).HasMaxLength(4000);
            entity.Property(e => e.GrantedScopes).HasMaxLength(1000);

            entity.HasIndex(e => e.InstagramUserId).IsUnique();
            entity.HasIndex(e => e.IsActive);
        }
    }
}
