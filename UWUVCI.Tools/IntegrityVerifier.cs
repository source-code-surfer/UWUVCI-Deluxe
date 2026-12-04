using System;
using System.IO;
using System.Security.Cryptography;

namespace UWUVCI.Tools
{
    public static class IntegrityVerifier
    {
        public static bool VerifySha256(string filePath, string expectedSha256)
        {
            if (string.IsNullOrWhiteSpace(expectedSha256))
                return false;
            string actual = Sha256(filePath);
            return string.Equals(actual, expectedSha256, StringComparison.OrdinalIgnoreCase);
        }

        public static string Sha256(string filePath)
        {
            using var sha = SHA256.Create();
            using var stream = File.OpenRead(filePath);
            byte[] hash = sha.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
    }
}
