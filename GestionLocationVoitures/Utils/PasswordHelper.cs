using System;
using System.Security.Cryptography;
using System.Text;

namespace GestionLocationVoitures.Utils
{
    public static class PasswordHelper
    {
        public static string Hash(string plainPassword)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainPassword));
            return Convert.ToHexString(bytes);
        }

        public static bool Verify(string plainPassword, string storedHash)
        {
            if (string.IsNullOrWhiteSpace(plainPassword) || string.IsNullOrWhiteSpace(storedHash))
                return false;

            return string.Equals(Hash(plainPassword), storedHash, StringComparison.OrdinalIgnoreCase);
        }
    }
}