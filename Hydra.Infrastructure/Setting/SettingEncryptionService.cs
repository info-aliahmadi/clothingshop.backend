using Hydra.Kernel.Setting.Interface;
using Microsoft.AspNetCore.DataProtection;

namespace Hydra.Infrastructure.Setting;

// Retain the existing purpose chain so protected records remain readable across upgrades.
public sealed class SettingEncryptionService(IDataProtectionProvider provider) : ISettingEncryptionService
{
    private IDataProtector Protector(string key) => provider.CreateProtector("Hydra.Settings", key);
    public string Encrypt(string key, string value) => Protector(key).Protect(value);
    public string Decrypt(string key, string value) => Protector(key).Unprotect(value);
}
