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
