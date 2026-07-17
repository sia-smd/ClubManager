namespace pool.Helper;

/// <summary>
/// نام‌ها و برچسب‌های مربوط به نوع سرویس بوفه.
/// </summary>
public static class BuffetLabels
{
    /// <summary>متن جستجو در TypeServiceName برای تشخیص نوع بوفه.</summary>
    public const string TypeNameMarker = "بوفه";

    /// <summary>برچسب نمایشی در گزارش‌ها و UI.</summary>
    public const string DisplayName = "بوفه";

    public const string SaleDescriptionPrefix = "فروش بوفه: ";
}

public static class CreditConstraints
{
    public const int MaxDescriptionLength = 200;
}
