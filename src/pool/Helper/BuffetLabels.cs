namespace pool.Helper;

/// <summary>
/// نام‌ها و برچسب‌های مربوط به فروشگاه (قبلاً بوفه).
/// </summary>
public static class BuffetLabels
{
    /// <summary>برچسب نمایشی در منو، گزارش‌ها و UI.</summary>
    public const string DisplayName = "فروشگاه";

    public const string SaleDescriptionPrefix = "فروش فروشگاه: ";

    /// <summary>شناسه قدیمی نوع سرویس در دیتابیس.</summary>
    public const string LegacyTypeNameMarker = "بوفه";

    /// <summary>شناسه جدید نوع سرویس.</summary>
    public const string TypeNameMarker = "فروشگاه";

    public static bool IsStoreTypeName(string? typeServiceName)
    {
        if (string.IsNullOrWhiteSpace(typeServiceName))
            return false;
        return typeServiceName.Contains(TypeNameMarker, StringComparison.Ordinal)
               || typeServiceName.Contains(LegacyTypeNameMarker, StringComparison.Ordinal);
    }
}

public static class CreditConstraints
{
    public const int MaxDescriptionLength = 200;
}
