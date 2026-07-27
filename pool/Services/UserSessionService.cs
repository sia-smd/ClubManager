using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;

namespace pool.Services;

public class UserSessionService
{
    private readonly PoolManagerContext _db;
    private readonly ClassScheduleService _scheduleService;

    public UserSessionService(PoolManagerContext db, ClassScheduleService scheduleService)
    {
        _db = db;
        _scheduleService = scheduleService;
    }

    public async Task GenerateSessionsAsync(
        int userCompanyServiceId,
        int sessionCount,
        int companyServiceId,
        DateOnly startDate)
    {
        if (sessionCount <= 0) return;

        var schedule = await _scheduleService.GetScheduleEntityAsync(companyServiceId);
        var classDays = schedule?.Days.Select(d => (DayOfWeek)d.DayOfWeek).ToList()
                        ?? [];

        var dates = SessionScheduleHelper.BuildSessionDates(startDate, sessionCount, classDays);
        if (dates.Count == 0)
            throw new InvalidOperationException("امکان ساخت جلسات با تاریخ شروع و روزهای انتخاب‌شده وجود ندارد");

        await AddSessionsAsync(userCompanyServiceId, dates, schedule);
    }

    /// <summary>
    /// جلسات را دقیقاً برای روزهای برگزاری پکیج در بازه شروع تا پایان می‌سازد (حتی تاریخ‌های گذشته).
    /// </summary>
    public async Task<int> GenerateSessionsInPackageRangeAsync(
        int userCompanyServiceId,
        int companyServiceId,
        DateOnly packageStart,
        DateOnly packageEnd)
    {
        if (packageEnd < packageStart)
            throw new InvalidOperationException("بازه تاریخ پکیج نامعتبر است");

        var schedule = await _scheduleService.GetScheduleEntityAsync(companyServiceId);
        var classDays = schedule?.Days.Select(d => (DayOfWeek)d.DayOfWeek).ToList()
                        ?? [];

        if (classDays.Count == 0)
            throw new InvalidOperationException("برای این پکیج روزهای برگزاری کلاس تعریف نشده است");

        var dates = SessionScheduleHelper.BuildSessionDatesInRange(packageStart, packageEnd, classDays);
        if (dates.Count == 0)
            throw new InvalidOperationException("در بازه پکیج هیچ جلسهٔ منطبق با روزهای برگزاری یافت نشد");

        await AddSessionsAsync(userCompanyServiceId, dates, schedule);
        return dates.Count;
    }

    private async Task AddSessionsAsync(
        int userCompanyServiceId,
        List<DateOnly> dates,
        ClassSchedule? schedule)
    {
        var sessions = dates.Select((date, index) => new UserSession
        {
            UserCompanyServiceId = userCompanyServiceId,
            SessionNumber = index + 1,
            ScheduledDate = date,
            StartTime = schedule?.StartTime,
            EndTime = schedule?.EndTime,
            IsAttended = false
        }).ToList();

        _db.UserSessions.AddRange(sessions);
        await _db.SaveChangesAsync();
    }
}
