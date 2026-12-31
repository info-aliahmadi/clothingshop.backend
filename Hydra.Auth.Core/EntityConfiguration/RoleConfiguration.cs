using Hydra.Auth.Constants;
using Hydra.Auth.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Auth.EntityConfiguration
{
    public class RoleConfiguration : IEntityTypeConfiguration<Role>
    {
        public void Configure(EntityTypeBuilder<Role> builder)
        {
            builder.ToTable("Role", "Auth");
            builder.HasKey(o => o.Id);
            builder.Property(o => o.Name).HasMaxLength(70);
            builder.Property(o => o.NormalizedName).HasMaxLength(50);
            builder.Property(o => o.ConcurrencyStamp).HasMaxLength(50);
            builder.HasMany(e => e.Permissions).WithMany(x => x.Roles)
                .UsingEntity(join => join.ToTable("permission_role", "Auth"));
            builder.HasMany(x => x.UserRoles).WithOne(x => x.Role).HasForeignKey(x => x.RoleId);

            // Keep the original null concurrency stamps instead of generating new GUIDs during model creation.
            builder.HasData(new
            {
                Id = 1,
                Name = RoleTypes.SUPERADMIN,
                NormalizedName = RoleTypes.SUPERADMIN,
            }, new
            {
                Id = 2,
                Name = RoleTypes.ADMIN,
                NormalizedName = RoleTypes.ADMIN,
            }, new
            {
                Id = 3,
                Name = RoleTypes.USER,
                NormalizedName = RoleTypes.USER,
            }, new
            {
                Id = 4,
                Name = RoleTypes.SUPERVISER,
                NormalizedName = RoleTypes.SUPERVISER,
            }, new
            {
                Id = 5,
                Name = RoleTypes.GUEST,
                NormalizedName = RoleTypes.GUEST,
            });


        }
    }
}
