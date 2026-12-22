using System.Globalization;

namespace pool.Helper;

public static class JalaliDateHelper
{
    public static string DayOfWeekFarsi(DayOfWeek day) => day switch
    {
        DayOfWeek.Saturday => "شنبه",
        DayOfWeek.Sunday => "یکشنبه",
        DayOfWeek.Monday => "دوشنبه",
        DayOfWeek.Tuesday => "سه‌شنبه",
        DayOfWeek.Wednesday => "چهارشنبه",
        DayOfWeek.Thursday => "پنجشنبه",
        DayOfWeek.Friday => "جمعه",
        _ => day.ToString()
    };

    public static string FormatDate(DateOnly date)
    {
        var pc = new PersianCalendar();
        var dt = date.ToDateTime(TimeOnly.MinValue);
        return $"{pc.GetYear(dt):0000}/{pc.GetMonth(dt):00}/{pc.GetDayOfMonth(dt):00}";
    }

    public static string FormatDate(DateTime date)
        => FormatDate(DateOnly.FromDateTime(date));

    public static string FormatDateTime(DateTime date)
    {
        var pc = new PersianCalendar();
        return $"{pc.GetYear(date):0000}/{pc.GetMonth(date):00}/{pc.GetDayOfMonth(date):00} {date.Hour:00}:{date.Minute:00}";
    }

    public static string? FormatDateOrNull(DateOnly? date)
        => date.HasValue ? FormatDate(date.Value) : null;

    public static string? FormatDateOrNull(DateTime? date)
        => date.HasValue ? FormatDate(date.Value) : null;

    public static string? FormatDateTimeOrNull(DateTime? date)
        => date.HasValue ? FormatDateTime(date.Value) : null;
}
