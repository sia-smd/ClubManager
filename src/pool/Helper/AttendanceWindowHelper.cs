namespace pool.Helper;

public static class AttendanceWindowHelper
{
    public const int BufferMinutes = 30;

    public static (DateTime WindowStart, DateTime WindowEnd) GetWindow(
        DateOnly date, TimeSpan startTime, TimeSpan endTime, int bufferMinutes = BufferMinutes)
    {
        var windowStart = date.ToDateTime(TimeOnly.FromTimeSpan(startTime)).AddMinutes(-bufferMinutes);
        var windowEnd = date.ToDateTime(TimeOnly.FromTimeSpan(endTime)).AddMinutes(bufferMinutes);
        return (windowStart, windowEnd);
    }

    public static bool IsOpen(DateOnly date, TimeSpan startTime, TimeSpan endTime, DateTime? now = null)
    {
        now ??= DateTime.Now;
        var (start, end) = GetWindow(date, startTime, endTime);
        return now >= start && now <= end;
    }
}
