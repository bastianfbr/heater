using System.Security.Cryptography;
using System.Text;

namespace Heater.Core;

/// <summary>Trame : compteur (8 hex) + AES-128-CBC (hex) + SHA-256 (64 hex).</summary>
public static class PhilipsCrypto
{
    private const string Secret = "JiangPan";

    public static string Encrypt(string counter, string clearText)
    {
        using var aes = CreateAes(counter, out var iv);
        var cipher = Convert.ToHexString(aes.EncryptCbc(Encoding.UTF8.GetBytes(clearText), iv));
        return counter + cipher + Digest(counter + cipher);
    }

    public static bool TryDecrypt(string frame, out string clearText)
    {
        clearText = "";
        if (frame.Length < 8 + 32 + 64) return false;
        var body = frame[..^64];
        if (!string.Equals(Digest(body), frame[^64..], StringComparison.Ordinal)) return false;
        try
        {
            using var aes = CreateAes(body[..8], out var iv);
            clearText = Encoding.UTF8.GetString(aes.DecryptCbc(Convert.FromHexString(body[8..]), iv));
            return true;
        }
        catch (Exception e) when (e is FormatException or CryptographicException)
        {
            return false;
        }
    }

    private static Aes CreateAes(string counter, out byte[] iv)
    {
        var k = Convert.ToHexString(MD5.HashData(Encoding.ASCII.GetBytes(Secret + counter)));
        var aes = Aes.Create();
        aes.Key = Encoding.ASCII.GetBytes(k[..16]);
        iv = Encoding.ASCII.GetBytes(k[16..]);
        return aes;
    }

    private static string Digest(string s) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(s)));
}
