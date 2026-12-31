using Hydra.Kernel.Setting.Models;
using Hydra.Kernel.Enums;
using Microsoft.AspNetCore.Identity;

namespace Hydra.Auth.Domain
{
    public class User : IdentityUser<int>
    {
        public User() { } // EF materializes existing preferences without applying new defaults.

        public User(ShopOptions shop)
        {
            DefaultLanguage = shop.DefaultLanguage;
            DefaultTheme = shop.DefaultTheme;
        }

        [PersonalData]
        public string? Name { get; set; }

        //[PersonalData]
        //public DateTime DOB { get; set; }

        [PersonalData]
        public DateTime? RegisterDate { get; set; }

        [PersonalData]
        public LanguageType? DefaultLanguage { get; set; }

        [PersonalData]
        public ThemeType? DefaultTheme { get; set; }

        [PersonalData]
        public string? Avatar { get; set; }

        public ICollection<UserRole> UserRoles { get; set; }

    }
}
