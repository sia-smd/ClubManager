using System.Globalization;

namespace pool.Helper;

public static class DateParseHelper
{
    public static DateOnly ParseToDateOnly(string? paidDate, DateOnly? fallback = null)
    {
        fallback ??= DateOnly.FromDateTime(DateTime.Today);

        if (string.IsNullOrWhiteSpace(paidDate))
            return fallback.Value;

        var value = paidDate.Trim().Replace("/", "-");
        if (DateOnly.TryParse(value, CultureInfo.InvariantCulture, out var gregorian))
            return gregorian;

        var parts = paidDate.Split(['/', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 3
            && int.TryParse(parts[0], out var y)
            && int.TryParse(parts[1], out var m)
            && int.TryParse(parts[2], out var d))
        {
            if (y < 1500)
            {
                var jalali = new PersianCalendar();
                var dt = jalali.ToDateTime(y, m, d, 0, 0, 0, 0);
                return DateOnly.FromDateTime(dt);
            }
            return new DateOnly(y, m, d);
        }

        return fallback.Value;
    }

    public static DateOnly? TryParseToDateOnly(string? date)
    {
        if (string.IsNullOrWhiteSpace(date))
            return null;

        var value = date.Trim().Replace("/", "-");
        if (DateOnly.TryParse(value, CultureInfo.InvariantCulture, out var gregorian))
            return gregorian;

        var parts = date.Split(['/', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 3
            && int.TryParse(parts[0], out var y)
            && int.TryParse(parts[1], out var m)
            && int.TryParse(parts[2], out var d))
        {
            if (y < 1500)
            {
                var jalali = new PersianCalendar();
                var dt = jalali.ToDateTime(y, m, d, 0, 0, 0, 0);
                return DateOnly.FromDateTime(dt);
            }
            return new DateOnly(y, m, d);
        }

        return null;
    }
}
