namespace Hydra.Kernel.Setting.Interface;

public interface ISettingEncryptionService
{
    string Encrypt(string key, string value);
    string Decrypt(string key, string value);
}
