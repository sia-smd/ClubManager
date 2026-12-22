namespace pool.Helper;

public static class ClassScheduleDefaults
{
    public static readonly TimeSpan StartTime = TimeSpan.FromHours(8);
    public static readonly TimeSpan EndTime = TimeSpan.FromHours(9).Add(TimeSpan.FromMinutes(30));

    public const string StartTimeText = "08:00";
    public const string EndTimeText = "09:30";
}

public static class EnrollmentDefaults
{
    /// <summary>
    /// اگر پکیج جلسه‌ای DurationDays نداشته باشد، پایان ثبت‌نام = آخرین جلسه + این تعداد روز.
    /// </summary>
    public const int SessionEndPadDays = 7;
}

public static class SessionScheduleDefaults
{
    /// <summary>فاصله روزها وقتی روز کلاس تعریف نشده (هر جلسه یک هفته بعد).</summary>
    public const int DaysBetweenSessionsWithoutSchedule = 7;

    /// <summary>سقف پیمایش روز برای پیدا کردن تاریخ جلسات در بازه پکیج.</summary>
    public const int MaxDateScanDays = 800;
}

public static class UnitDefaults
{
    public const string PrimaryUnitName = "واحد اصلی";
}

public static class SubscriptionDefaults
{
    /// <summary>روزهای عضویت رایگان هنگام ساخت باشگاه توسط سوپر ادمین.</summary>
    public const int InitialFreeMembershipDays = 30;
}

public static class TeacherAssignmentDefaults
{
    /// <summary>افق شمارش حضور برای مربی بدون EndDate.</summary>
    public const int OpenEndedHorizonYears = 1;
}
