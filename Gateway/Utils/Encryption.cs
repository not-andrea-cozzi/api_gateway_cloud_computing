using System.Security.Cryptography;
using System.Text;

namespace Gateway.Utils;

public class Encryption
{
    private const int KeySize = 256;
    private const int IvSize = 16; 

    public static string Encrypt(string plainText, string key)
    {
        if (string.IsNullOrEmpty(plainText)) return plainText;

        byte[] keyBytes = DeriveKey(key);

        using var aes = Aes.Create();
        aes.KeySize = KeySize;
        aes.GenerateIV(); 
        var iv = aes.IV;

        using var encryptor = aes.CreateEncryptor(keyBytes, iv);
        using var ms = new MemoryStream();
        
        ms.Write(iv, 0, iv.Length);

        using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
        using (var sw = new StreamWriter(cs))
        {
            sw.Write(plainText);
        }

        return Convert.ToBase64String(ms.ToArray());
    }

    public static string Decrypt(string cipherText, string key)
    {
        if (string.IsNullOrEmpty(cipherText)) return cipherText;

        byte[] fullCipher = Convert.FromBase64String(cipherText);
        byte[] keyBytes = DeriveKey(key);
        byte[] iv = new byte[IvSize];
        byte[] cipher = new byte[fullCipher.Length - IvSize];

        Buffer.BlockCopy(fullCipher, 0, iv, 0, IvSize);
        Buffer.BlockCopy(fullCipher, IvSize, cipher, 0, cipher.Length);

        using var aes = Aes.Create();
        aes.KeySize = KeySize;

        using var decryptor = aes.CreateDecryptor(keyBytes, iv);
        using var ms = new MemoryStream(cipher);
        using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
        using var sr = new StreamReader(cs);

        return sr.ReadToEnd();
    }

    private static byte[] DeriveKey(string key)
    {
        using var sha256 = SHA256.Create();
        return sha256.ComputeHash(Encoding.UTF8.GetBytes(key));
    }
}