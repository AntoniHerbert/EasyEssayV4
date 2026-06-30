using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace EasyEssay.Application.Common;

public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 64;
    private const int DegreeOfParallelism = 4;
    private const int MemorySize = 65536; // 64 MB
    private const int Iterations = 3;

    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = ComputeHash(password, salt);

        return $"{Convert.ToBase64String(hash)}.{Convert.ToBase64String(salt)}";
    }

    public static bool VerifyPassword(string storedHash, string suppliedPassword)
    {
        var parts = storedHash.Split('.');
        if (parts.Length != 2) return false;

        try
        {
            var hash = Convert.FromBase64String(parts[0]);
            var salt = Convert.FromBase64String(parts[1]);
            var computedHash = ComputeHash(suppliedPassword, salt);

            return CryptographicOperations.FixedTimeEquals(hash, computedHash);
        }
        catch
        {
            return false;
        }
    }

    private static byte[] ComputeHash(string password, byte[] salt)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password));
        argon2.Salt = salt;
        argon2.DegreeOfParallelism = DegreeOfParallelism;
        argon2.MemorySize = MemorySize;
        argon2.Iterations = Iterations;
        return argon2.GetBytes(HashSize);
    }
}
