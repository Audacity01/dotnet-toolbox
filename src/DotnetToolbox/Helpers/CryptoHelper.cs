using System;
using System.Security.Cryptography;
using System.Text;

namespace DotnetToolbox.Helpers
{
    public static class CryptoHelper
    {
        public static string HashSha256(string input)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        }

        public static string GenerateToken(int length = 32)
        {
            var bytes = new byte[length];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

        public static string GenerateApiKey(string prefix = "sk")
        {
            var bytes = new byte[24];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            var key = Convert.ToBase64String(bytes).Replace("+", "").Replace("/", "").Replace("=", "");
            return $"{prefix}_{key}";
        }
    }
}
