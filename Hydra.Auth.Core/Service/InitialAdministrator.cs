using System.Net.Mail;
using Hydra.Auth.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hydra.Auth.Service;

public sealed class InitialAdministrator(UserManager<User> users, RoleManager<Role> roles, Hydra.Kernel.Setting.Interface.IShopSettingService shop)
{
    public async Task<bool> CreateAsync(string? name, string? email, string? phone, string? password)
    {
        name = name?.Trim();
        email = email?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 100 || string.IsNullOrEmpty(email) ||
            email.Length > 254 || !MailAddress.TryCreate(email, out var address) || address.Address != email ||
            string.IsNullOrWhiteSpace(password) || password.Length < 12 ||
            (!string.IsNullOrEmpty(phone) && !System.Text.RegularExpressions.Regex.IsMatch(phone, @"\A\+?[0-9]{7,15}\z")))
            return false;

        if (await users.Users.IgnoreQueryFilters().AnyAsync()) return false;
        const string role = "SUPERADMIN";
        if (!await roles.RoleExistsAsync(role) &&
            !(await roles.CreateAsync(new Role { Name = role })).Succeeded) return false;
        var user = new User(shop.Current)
        {
            Name = name, Email = email, UserName = email,
            PhoneNumber = string.IsNullOrEmpty(phone) ? null : phone, RegisterDate = DateTime.UtcNow
        };
        if (!(await users.CreateAsync(user, password)).Succeeded ||
            !(await users.AddToRoleAsync(user, role)).Succeeded) return false;
        return true;
    }
}
