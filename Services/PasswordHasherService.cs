using System.Security.Cryptography;

namespace StoreApp.Services
{
    public class PasswordHasherService : IPasswordHasherService
    {
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 100_000;
        private const string Prefix = "PBKDF2$SHA256";

        public string HashPassword(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
        }

        public bool VerifyPassword(string password, string storedHash, out bool needsRehash)
        {
            needsRehash = false;
            if (string.IsNullOrEmpty(storedHash) || string.IsNullOrEmpty(password))
            {
                return false;
            }

            var parts = storedHash.Split('$');
            if (parts.Length == 5 && parts[0] == "PBKDF2" && parts[1] == "SHA256")
            {
                if (!int.TryParse(parts[2], out var iterations))
                {
                    return false;
                }

                try
                {
                    var salt = Convert.FromBase64String(parts[3]);
                    var expectedKey = Convert.FromBase64String(parts[4]);
                    var actualKey = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expectedKey.Length);
                    var match = CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
                    if (match && iterations < Iterations)
                    {
                        needsRehash = true;
                    }
                    return match;
                }
                catch (FormatException)
                {
                    return false;
                }
            }

            // Legacy plaintext migration support: if an old row exists in DB before hashing was added
            if (string.Equals(password, storedHash, StringComparison.Ordinal))
            {
                needsRehash = true;
                return true;
            }

            return false;
        }
    }
}
