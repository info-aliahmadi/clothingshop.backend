using Hydra.Auth.Domain;
using Hydra.Socials.Core.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Socials.Core.Seed
{
    public class SocialPermissionConfiguration : IEntityTypeConfiguration<Permission>
    {
        public static int INCREMENTER = 6000;

        public void Configure(EntityTypeBuilder<Permission> builder)
        {
            builder.HasData(
                new Permission
                {
                    Id = INCREMENTER + 1,
                    Name = SocialPermissionTypes.SOCIALS_INSTAGRAM_CONNECTION,
                    NormalizedName = SocialPermissionTypes.SOCIALS_INSTAGRAM_CONNECTION,
                },
                new Permission
                {
                    Id = INCREMENTER + 2,
                    Name = SocialPermissionTypes.SOCIALS_INSTAGRAM_INBOX,
                    NormalizedName = SocialPermissionTypes.SOCIALS_INSTAGRAM_INBOX,
                },
                new Permission
                {
                    Id = INCREMENTER + 3,
                    Name = SocialPermissionTypes.SOCIALS_INSTAGRAM_PUBLISH,
                    NormalizedName = SocialPermissionTypes.SOCIALS_INSTAGRAM_PUBLISH,
                },
                new Permission
                {
                    Id = INCREMENTER + 4,
                    Name = SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS,
                    NormalizedName = SocialPermissionTypes.SOCIALS_INSTAGRAM_COMMENTS,
                },
                new Permission
                {
                    Id = INCREMENTER + 5,
                    Name = SocialPermissionTypes.SOCIALS_INSTAGRAM_INSIGHTS,
                    NormalizedName = SocialPermissionTypes.SOCIALS_INSTAGRAM_INSIGHTS,
                });
        }
    }
}
