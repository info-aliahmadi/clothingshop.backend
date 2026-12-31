using Hydra.Auth.Domain;
using Hydra.Common.Core.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hydra.Common.Core.Seed
{
    public class SettingPermissionConfiguration : IEntityTypeConfiguration<Permission>
    {
        public static int INCREMENTER = 7000;

        public void Configure(EntityTypeBuilder<Permission> builder)
        {
            builder.HasData(
                new Permission
                {
                    Id = INCREMENTER + 1,
                    Name = SettingPermissionTypes.SETTING_DATABASE_BACKUP_MANAGEMENT,
                    NormalizedName = SettingPermissionTypes.SETTING_DATABASE_BACKUP_MANAGEMENT,
                },
                new Permission
                {
                    Id = INCREMENTER + 2,
                    Name = SettingPermissionTypes.SETTING_LOGS_MANAGEMENT,
                    NormalizedName = SettingPermissionTypes.SETTING_LOGS_MANAGEMENT,
                },
                new Permission
                {
                    Id = INCREMENTER + 3,
                    Name = SettingPermissionTypes.SETTING_SHIPPING_MANAGEMENT,
                    NormalizedName = SettingPermissionTypes.SETTING_SHIPPING_MANAGEMENT,
                },
                new Permission
                {
                    Id = INCREMENTER + 4,
                    Name = SettingPermissionTypes.SETTING_GENERAL_MANAGEMENT,
                    NormalizedName = SettingPermissionTypes.SETTING_GENERAL_MANAGEMENT,
                },
                new Permission
                {
                    Id = INCREMENTER + 5,
                    Name = SettingPermissionTypes.SETTING_ORDER_MANAGEMENT,
                    NormalizedName = SettingPermissionTypes.SETTING_ORDER_MANAGEMENT,
                },
                new Permission
                {
                    Id = INCREMENTER + 6,
                    Name = SettingPermissionTypes.SETTING_NOTIFICATION_MANAGEMENT,
                    NormalizedName = SettingPermissionTypes.SETTING_NOTIFICATION_MANAGEMENT,
                },
                new Permission
                {
                    Id = INCREMENTER + 7,
                    Name = SettingPermissionTypes.SETTING_PAYMENT_MANAGEMENT,
                    NormalizedName = SettingPermissionTypes.SETTING_PAYMENT_MANAGEMENT,
                });
        }
    }
}
