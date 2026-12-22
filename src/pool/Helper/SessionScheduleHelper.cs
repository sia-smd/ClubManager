namespace pool.Helper;

public static class SessionScheduleHelper
{
    public static List<DateOnly> BuildSessionDates(
        DateOnly startDate,
        int sessionCount,
        IReadOnlyCollection<DayOfWeek> classDays)
    {
        if (sessionCount <= 0) return [];
        if (classDays.Count == 0)
        {
            return Enumerable.Range(0, sessionCount)
                .Select(i => startDate.AddDays(i * SessionScheduleDefaults.DaysBetweenSessionsWithoutSchedule))
                .ToList();
        }

        var daySet = classDays.ToHashSet();
        var dates = new List<DateOnly>(sessionCount);
        var date = startDate;
        var guard = 0;

        while (dates.Count < sessionCount && guard < SessionScheduleDefaults.MaxDateScanDays)
        {
            if (daySet.Contains(date.DayOfWeek))
                dates.Add(date);
            date = date.AddDays(1);
            guard++;
        }

        return dates;
    }

    /// <summary>
    /// تمام تاریخ‌های برگزاری کلاس بین start و end (شامل هر دو)، حتی اگر گذشته باشند.
    /// </summary>
    public static List<DateOnly> BuildSessionDatesInRange(
        DateOnly startDate,
        DateOnly endDate,
        IReadOnlyCollection<DayOfWeek> classDays)
    {
        if (endDate < startDate) return [];
        if (classDays.Count == 0) return [];

        var daySet = classDays.ToHashSet();
        var dates = new List<DateOnly>();
        var date = startDate;
        var guard = 0;

        while (date <= endDate && guard < SessionScheduleDefaults.MaxDateScanDays)
        {
            if (daySet.Contains(date.DayOfWeek))
                dates.Add(date);
            date = date.AddDays(1);
            guard++;
        }

        return dates;
    }
}
