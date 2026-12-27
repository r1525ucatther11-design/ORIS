using System.Text;

namespace DotAndGame.Shared;

public static class Crypto
{
    private static readonly byte[] Key = Encoding.UTF8.GetBytes("Bunker2026SecretKey!");

    public static string Encrypt(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return plain;
        var data = Encoding.UTF8.GetBytes(plain);
        for (int i = 0; i < data.Length; i++)
            data[i] ^= Key[i % Key.Length];
        return Convert.ToBase64String(data);
    }

    public static string Decrypt(string cipher)
    {
        if (string.IsNullOrEmpty(cipher)) return cipher;
        var data = Convert.FromBase64String(cipher);
        for (int i = 0; i < data.Length; i++)
            data[i] ^= Key[i % Key.Length];
        return Encoding.UTF8.GetString(data);
    }
}
