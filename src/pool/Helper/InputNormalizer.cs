namespace pool.Helper;

public static class InputNormalizer
{
    private const string PersianDigits = "۰۱۲۳۴۵۶۷۸۹";
    private const string ArabicDigits = "٠١٢٣٤٥٦٧٨٩";

    public static string NormalizeDigits(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var chars = value.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            var persianIndex = PersianDigits.IndexOf(chars[i]);
            if (persianIndex >= 0)
            {
                chars[i] = (char)('0' + persianIndex);
                continue;
            }

            var arabicIndex = ArabicDigits.IndexOf(chars[i]);
            if (arabicIndex >= 0)
                chars[i] = (char)('0' + arabicIndex);
        }

        return new string(chars);
    }

    public static string NormalizeLoginIdentifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return NormalizeDigits(value.Trim());
    }
}
