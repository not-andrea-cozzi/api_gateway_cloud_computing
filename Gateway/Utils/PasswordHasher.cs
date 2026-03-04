using System.Security.Cryptography;
using System.Text;

namespace Gateway.Utils;

public static class PasswordHasher
{
    private const char Delimiter = '.';

    private static byte[] GenerateSalt(int size = 32)
    {
        return RandomNumberGenerator.GetBytes(size);
    }

    public static string HashPasswordToString(string password, int saltSize = 16)
    {
        var salt = GenerateSalt(saltSize);
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        
        using (var sha256 = SHA256.Create())
        {
            var combinedBytes = new byte[passwordBytes.Length + salt.Length];
            Buffer.BlockCopy(passwordBytes, 0, combinedBytes, 0, passwordBytes.Length);
            Buffer.BlockCopy(salt, 0, combinedBytes, passwordBytes.Length, salt.Length);
            
            var hashBytes = sha256.ComputeHash(combinedBytes);
            
            return $"{Convert.ToHexStringLower(salt)}{Delimiter}{Convert.ToHexStringLower(hashBytes)}";
        }
    }

    public static bool VerifyPassword(string password, string storedHashWithSalt)
    {
        if (string.IsNullOrWhiteSpace(storedHashWithSalt) || !storedHashWithSalt.Contains(Delimiter))
            return false;

        var parts = storedHashWithSalt.Split(Delimiter);
        if (parts.Length != 2) return false;

        var salt = Convert.FromHexString(parts[0]);
        var storedHash = Convert.FromHexString(parts[1]);

        var passwordBytes = Encoding.UTF8.GetBytes(password);

        using (var sha256 = SHA256.Create())
        {
            var combinedBytes = new byte[passwordBytes.Length + salt.Length];
            Buffer.BlockCopy(passwordBytes, 0, combinedBytes, 0, passwordBytes.Length);
            Buffer.BlockCopy(salt, 0, combinedBytes, passwordBytes.Length, salt.Length);
            
            var computedHash = sha256.ComputeHash(combinedBytes);

            return CryptographicOperations.FixedTimeEquals(computedHash, storedHash);
        }
    }
}