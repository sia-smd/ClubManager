namespace pool.Helper;

public static class LoginIdentifierNormalizer
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var digits = new string(InputNormalizer.NormalizeDigits(value.Trim())
            .Where(char.IsDigit)
            .ToArray());

        if (string.IsNullOrEmpty(digits))
            return string.Empty;

        if (digits.StartsWith("98") && digits.Length == 12)
            digits = "0" + digits[2..];

        if (digits.Length == 10 && digits.StartsWith('9'))
            digits = "0" + digits;

        return digits;
    }

    public static bool AreEquivalent(string? a, string? b)
    {
        var left = Normalize(a);
        var right = Normalize(b);

        if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right))
            return false;

        if (left == right)
            return true;

        return left.TrimStart('0') == right.TrimStart('0');
    }

    public static bool IsValidMobile(string? value)
    {
        var normalized = Normalize(value);
        return normalized.Length == 11 && normalized.StartsWith("09");
    }
}
