using System.Security.Cryptography;
using System.Text;

namespace VetClinic.Mcp
{
    public static class McpTokenHelper
    {
        // 32 random bytes -> 64 hex characters
        public static string Generate() =>
            Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        // SHA-256 "fingerprint" of a token
        public static string Hash(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}