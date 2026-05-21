using System.Security.Cryptography;
using System.Text;

namespace pool.Helper;

/// <summary>
/// خروجی معادل SQL: CONVERT(VARCHAR(32), HASHBYTES('MD5', @password), 2)
/// </summary>
public static class PasswordHasher
{
    public static string ToMd5Hex(string input, Encoding encoding)
    {
        var hash = MD5.HashData(encoding.GetBytes(input));
        return Convert.ToHexString(hash);
    }

    /// <summary>برای رشته‌های NVARCHAR در SQL</summary>
    public static string ToMd5HexUnicode(string input) =>
        ToMd5Hex(input, Encoding.Unicode);

    /// <summary>برای رشته‌های VARCHAR در SQL</summary>
    public static string ToMd5HexAnsi(string input) =>
        ToMd5Hex(input, Encoding.ASCII);

    public static bool Verify(string plainPassword, string? storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash))
            return false;

        storedHash = storedHash.Trim();

        return string.Equals(ToMd5HexUnicode(plainPassword), storedHash, StringComparison.OrdinalIgnoreCase)
            || string.Equals(ToMd5HexAnsi(plainPassword), storedHash, StringComparison.OrdinalIgnoreCase);
    }
}
