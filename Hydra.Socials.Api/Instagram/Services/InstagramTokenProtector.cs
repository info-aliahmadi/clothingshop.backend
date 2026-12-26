using System.Security.Cryptography;
using System.Text;
using Hydra.Socials.Core.Instagram.Configuration;
using Microsoft.Extensions.Options;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramTokenProtector
    {
        private readonly byte[] _key;

        public InstagramTokenProtector(IOptions<InstagramOptions> options)
        {
            var secret = options.Value.AppSecret;
            if (string.IsNullOrWhiteSpace(secret))
            {
                secret = "hydra-socials-dev-placeholder-secret";
            }

            _key = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        }

        public string Protect(string plainText)
        {
            var nonce = RandomNumberGenerator.GetBytes(12);
            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            var cipher = new byte[plainBytes.Length];
            var tag = new byte[16];

            using var aes = new AesGcm(_key, tag.Length);
            aes.Encrypt(nonce, plainBytes, cipher, tag);

            var payload = new byte[nonce.Length + tag.Length + cipher.Length];
            Buffer.BlockCopy(nonce, 0, payload, 0, nonce.Length);
            Buffer.BlockCopy(tag, 0, payload, nonce.Length, tag.Length);
            Buffer.BlockCopy(cipher, 0, payload, nonce.Length + tag.Length, cipher.Length);
            return Convert.ToBase64String(payload);
        }

        public string Unprotect(string protectedText)
        {
            var payload = Convert.FromBase64String(protectedText);
            if (payload.Length < 28)
            {
                throw new CryptographicException("Invalid protected token payload.");
            }

            var nonce = payload.AsSpan(0, 12);
            var tag = payload.AsSpan(12, 16);
            var cipher = payload.AsSpan(28);
            var plain = new byte[cipher.Length];

            using var aes = new AesGcm(_key, 16);
            aes.Decrypt(nonce, cipher, tag, plain);
            return Encoding.UTF8.GetString(plain);
        }
    }
}
