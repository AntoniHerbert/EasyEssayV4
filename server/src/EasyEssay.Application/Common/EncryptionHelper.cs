using System.Security.Cryptography;
using System.Text;

namespace EasyEssay.Application.Common;

/// <summary>
/// AES-256-GCM encryption for user messages.
/// </summary>
public static class EncryptionHelper
{
    private const int NonceSize = 12; // AES-GCM standard nonce size
    private const int TagSize = 16;   // AES-GCM standard tag size

    private static byte[] GetKey()
    {
        var key = Environment.GetEnvironmentVariable("ENCRYPTION_KEY");
        if (string.IsNullOrEmpty(key) || key.Length != 32)
            return Encoding.UTF8.GetBytes("0123456789abcdef0123456789abcdef");
        return Encoding.UTF8.GetBytes(key);
    }

    public static string Encrypt(string plainText)
    {
        try
        {
            var key = GetKey();
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            var cipherBytes = new byte[plainBytes.Length];
            var tag = new byte[TagSize];

            using var aesGcm = new AesGcm(key, TagSize);
            aesGcm.Encrypt(nonce, plainBytes, cipherBytes, tag);

            // Format: nonce + ciphertext + tag
            var result = new byte[nonce.Length + cipherBytes.Length + tag.Length];
            nonce.CopyTo(result, 0);
            cipherBytes.CopyTo(result, nonce.Length);
            tag.CopyTo(result, nonce.Length + cipherBytes.Length);

            return Convert.ToHexString(result).ToLower();
        }
        catch
        {
            return plainText;
        }
    }

    public static string Decrypt(string encryptedHex)
    {
        try
        {
            var encBytes = Convert.FromHexString(encryptedHex);
            if (encBytes.Length < NonceSize + TagSize)
                return encryptedHex;

            var key = GetKey();
            var nonce = encBytes[..NonceSize];
            var cipherText = encBytes[NonceSize..^TagSize];
            var tag = encBytes[^TagSize..];
            var plainBytes = new byte[cipherText.Length];

            using var aesGcm = new AesGcm(key, TagSize);
            aesGcm.Decrypt(nonce, cipherText, tag, plainBytes);

            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return encryptedHex;
        }
    }
}
