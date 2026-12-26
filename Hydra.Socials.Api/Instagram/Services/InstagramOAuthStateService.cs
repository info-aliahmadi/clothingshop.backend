using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Hydra.Socials.Core.Instagram.Configuration;
using Microsoft.Extensions.Options;

namespace Hydra.Socials.Api.Instagram.Services
{
    public class InstagramOAuthStateService
    {
        private readonly byte[] _key;

        public InstagramOAuthStateService(IOptions<InstagramOptions> options)
        {
            var secret = string.IsNullOrWhiteSpace(options.Value.AppSecret)
                ? "hydra-socials-dev-placeholder-secret"
                : options.Value.AppSecret;
            _key = SHA256.HashData(Encoding.UTF8.GetBytes("oauth-state:" + secret));
        }

        public string CreateState(int adminUserId)
        {
            var payload = new OAuthStatePayload
            {
                UserId = adminUserId,
                ExpiresAtUnix = DateTimeOffset.UtcNow.AddMinutes(15).ToUnixTimeSeconds(),
                Nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(8))
            };

            var json = JsonSerializer.Serialize(payload);
            var data = Encoding.UTF8.GetBytes(json);
            var sig = HMACSHA256.HashData(_key, data);
            return Base64UrlEncode(data) + "." + Base64UrlEncode(sig);
        }

        public bool TryValidate(string state, out int adminUserId)
        {
            adminUserId = 0;
            var parts = state.Split('.');
            if (parts.Length != 2)
            {
                return false;
            }

            try
            {
                var data = Base64UrlDecode(parts[0]);
                var sig = Base64UrlDecode(parts[1]);
                var expected = HMACSHA256.HashData(_key, data);
                if (!CryptographicOperations.FixedTimeEquals(sig, expected))
                {
                    return false;
                }

                var payload = JsonSerializer.Deserialize<OAuthStatePayload>(Encoding.UTF8.GetString(data));
                if (payload == null || payload.ExpiresAtUnix < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                {
                    return false;
                }

                adminUserId = payload.UserId;
                return adminUserId > 0;
            }
            catch
            {
                return false;
            }
        }

        private static string Base64UrlEncode(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] Base64UrlDecode(string input)
        {
            var padded = input.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
            }

            return Convert.FromBase64String(padded);
        }

        private sealed class OAuthStatePayload
        {
            public int UserId { get; set; }
            public long ExpiresAtUnix { get; set; }
            public string Nonce { get; set; } = string.Empty;
        }
    }
}
