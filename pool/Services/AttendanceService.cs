using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class AttendanceService
{
    private readonly PoolManagerContext _db;

    public AttendanceService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<List<TodayClassDto>> GetTodayClassesAsync(int companyId, DateOnly? date = null)
    {
        var now = DateTime.Now;
        var targetDate = date ?? DateOnly.FromDateTime(now);
        var dayOfWeek = (int)targetDate.DayOfWeek;

        var classes = await _db.ClassSchedules
            .Include(x => x.Days)
            .Include(x => x.CompanyService)
            .Include(x => x.ClassTeachers).ThenInclude(t => t.User)
            .Where(x => x.CompanyService.CompanyId == companyId
                        && x.CompanyService.IsActive == true
                        && x.Days.Any(d => d.DayOfWeek == dayOfWeek))
            .OrderBy(x => x.StartTime)
            .ToListAsync();

        var result = new List<TodayClassDto>();
        foreach (var cls in classes)
        {
            var enrolled = await _db.UserCompanyServices
                .CountAsync(x => x.CompanyServiceId == cls.CompanyServiceId
                                 && EnrollmentStatus.IsActiveRecord(x.StatusId)
                                 && (x.SessionsLeft ?? 0) > 0);

            var isOpen = AttendanceWindowHelper.IsOpen(targetDate, cls.StartTime, cls.EndTime, now);
            var dayNames = cls.Days
                .OrderBy(d => d.DayOfWeek)
                .Select(d => JalaliDateHelper.DayOfWeekFarsi((DayOfWeek)d.DayOfWeek));

            result.Add(new TodayClassDto
            {
                ClassScheduleId = cls.Id,
                CompanyServiceId = cls.CompanyServiceId,
                ServiceName = cls.CompanyService.ServiceName,
                DaysLabel = string.Join("، ", dayNames),
                StartTime = cls.StartTime.ToString(@"hh\:mm"),
                EndTime = cls.EndTime.ToString(@"hh\:mm"),
                Teachers = string.Join("، ", cls.ClassTeachers
                    .Where(t => t.EndDate == null)
                    .Select(t => ((t.User.FirstName ?? "") + " " + (t.User.LastName ?? "")).Trim())
                    .Where(n => n.Length > 0)),
                EnrolledCount = enrolled,
                IsAttendanceOpen = isOpen,
                StatusMessage = isOpen
                    ? "ثبت حضور فعال است"
                    : $"ثبت حضور از {AttendanceWindowHelper.BufferMinutes} دقیقه قبل از {cls.StartTime:hh\\:mm} تا {AttendanceWindowHelper.BufferMinutes} دقیقه بعد از {cls.EndTime:hh\\:mm}"
            });
        }

        return result;
    }

    public async Task<List<AttendanceStudentDto>> GetStudentsAsync(int classScheduleId, int companyId, DateOnly? date = null)
    {
        var now = DateTime.Now;
        var targetDate = date ?? DateOnly.FromDateTime(now);

        var schedule = await _db.ClassSchedules
            .Include(x => x.CompanyService)
            .FirstOrDefaultAsync(x => x.Id == classScheduleId && x.CompanyService.CompanyId == companyId)
            ?? throw new InvalidOperationException("کلاس یافت نشد");

        if (!AttendanceWindowHelper.IsOpen(targetDate, schedule.StartTime, schedule.EndTime, now))
            throw new InvalidOperationException("زمان ثبت حضور برای این کلاس باز نیست");

        var enrollments = await _db.UserCompanyServices
            .Include(x => x.User)
            .Include(x => x.UserSessions)
            .Where(x => x.CompanyServiceId == schedule.CompanyServiceId
                        && !EnrollmentStatus.IsRemoved(x.StatusId)
                        && x.UserSessions.Any(s => s.ScheduledDate == targetDate))
            .OrderBy(x => x.User!.FirstName)
            .ToListAsync();

        return enrollments.Select(e =>
        {
            var todaySession = e.UserSessions
                .Where(s => s.ScheduledDate == targetDate)
                .OrderBy(s => s.SessionNumber)
                .FirstOrDefault();

            if (todaySession is null)
                return null;

            return new AttendanceStudentDto
            {
                UserCompanyServiceId = e.Id,
                UserId = e.UserId ?? 0,
                FullName = ((e.User?.FirstName ?? "") + " " + (e.User?.LastName ?? "")).Trim(),
                Mobile = e.User?.Mobile,
                SessionsLeft = e.SessionsLeft ?? 0,
                TodaySessionId = todaySession.Id,
                TodaySessionNumber = todaySession.SessionNumber,
                IsAttendedToday = todaySession.IsAttended
            };
        })
        .Where(s => s is not null)
        .Cast<AttendanceStudentDto>()
        .OrderBy(s => s.IsAttendedToday)
        .ThenBy(s => s.FullName)
        .ToList();
    }

    public async Task MarkAttendanceAsync(MarkAttendanceRequestDto dto, int companyId, int markedByUserId)
    {
        var enrollment = await _db.UserCompanyServices
            .Include(x => x.UserSessions)
            .Include(x => x.CompanyService)
            .FirstOrDefaultAsync(x => x.Id == dto.UserCompanyServiceId
                                      && x.CompanyService.CompanyId == companyId)
            ?? throw new InvalidOperationException("ثبت‌نام یافت نشد");

        if (!dto.Present)
            throw new InvalidOperationException("فعلاً فقط ثبت حضور پشتیبانی می‌شود");

        UserSession? session = null;
        if (dto.UserSessionId is int sid && sid > 0)
        {
            session = enrollment.UserSessions.FirstOrDefault(s => s.Id == sid);
        }
        else
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            session = enrollment.UserSessions
                .Where(s => s.ScheduledDate == today && !s.IsAttended)
                .OrderBy(s => s.SessionNumber)
                .FirstOrDefault();
        }

        if (session is null)
            throw new InvalidOperationException("جلسه‌ای برای امروز یافت نشد");

        if (session.IsAttended)
            throw new InvalidOperationException("این جلسه قبلاً ثبت شده است");

        var start = session.StartTime ?? ClassScheduleDefaults.StartTime;
        var end = session.EndTime ?? ClassScheduleDefaults.EndTime;
        var sessionDate = session.ScheduledDate ?? DateOnly.FromDateTime(DateTime.Today);

        if (!AttendanceWindowHelper.IsOpen(sessionDate, start, end))
            throw new InvalidOperationException("زمان ثبت حضور برای این جلسه باز نیست");

        session.IsAttended = true;
        session.AttendedAt = DateTime.Now;
        session.MarkedByUserId = markedByUserId;

        enrollment.SessionsLeft = Math.Max(0, (enrollment.SessionsLeft ?? 0) - 1);
        if (enrollment.SessionsLeft == 0)
            enrollment.StatusId = EnrollmentStatus.Completed;

        await _db.SaveChangesAsync();
    }
}
