using System.Security.Cryptography;

namespace LegoClassLibrary.Security
{
    /// <summary>
    /// Hashes passwords with PBKDF2. The database saves "Salt.Hash", not the password.
    /// </summary>
    public static class PasswordHasher
    {
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const int Iterations = 600_000;

        /// <summary>Makes a hash from a new password.</summary>
        public static string Hash(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(Compute(password, salt));
        }

        /// <summary>Checks a password at login.</summary>
        public static bool Verify(string password, string passwordHash)
        {
            string[] parts = passwordHash.Split('.');
            if (parts.Length != 2)
                return false;   // old password without a hash

            byte[] salt = Convert.FromBase64String(parts[0]);
            byte[] expected = Convert.FromBase64String(parts[1]);
            return CryptographicOperations.FixedTimeEquals(Compute(password, salt), expected);
        }

        private static byte[] Compute(string password, byte[] salt)
        {
            return Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        }
    }
}
