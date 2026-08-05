using System.Globalization;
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

    /// <summary>
    /// تاریخچه حضور/غیاب عضو تا امروز (جلسات آینده حذف می‌شوند) — برای ربات.
    /// </summary>
    public async Task<BotAttendanceStatusDto> GetAttendanceStatusByMobileAsync(int companyId, string? mobile)
    {
        var normalized = LoginIdentifierNormalizer.Normalize(mobile);
        if (!LoginIdentifierNormalizer.IsValidMobile(normalized))
        {
            return new BotAttendanceStatusDto
            {
                Found = false,
                Message = "شماره موبایل معتبر نیست. لطفاً با /link شماره صحیح را ثبت کنید."
            };
        }

        var clubName = await _db.Companies.AsNoTracking()
            .Where(c => c.Id == companyId)
            .Select(c => c.CompanyName)
            .FirstOrDefaultAsync();

        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Mobile == normalized || u.Username == normalized)
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.Mobile })
            .FirstOrDefaultAsync();

        if (user is null)
        {
            var candidates = await _db.Users.AsNoTracking()
                .Where(u => u.Mobile != null && u.Mobile != "")
                .Select(u => new { u.Id, u.FirstName, u.LastName, u.Mobile })
                .ToListAsync();
            var match = candidates.FirstOrDefault(u => LoginIdentifierNormalizer.AreEquivalent(u.Mobile, normalized));
            if (match is null)
            {
                return new BotAttendanceStatusDto
                {
                    Found = false,
                    Message = "با این شماره در باشگاه عضوی پیدا نشد. اگر عضو هستید، همان موبایل ثبت‌نام را بفرستید."
                };
            }
            user = match;
        }

        var fullName = ((user.FirstName ?? "") + " " + (user.LastName ?? "")).Trim();
        if (string.IsNullOrWhiteSpace(fullName))
            fullName = "عضو گرامی";

        var today = DateOnly.FromDateTime(DateTime.Today);
        var enrollments = await _db.UserCompanyServices
            .AsNoTracking()
            .Include(e => e.CompanyService)
            .Include(e => e.UserSessions)
            .Where(e => e.UserId == user.Id
                        && e.CompanyService.CompanyId == companyId
                        && e.StatusId != EnrollmentStatus.Removed)
            .ToListAsync();

        var classes = new List<BotAttendanceClassDto>();
        foreach (var e in enrollments.OrderBy(x => x.CompanyService?.ServiceName))
        {
            var days = e.UserSessions
                .Where(s => s.ScheduledDate.HasValue && s.ScheduledDate.Value <= today)
                .OrderBy(s => s.ScheduledDate)
                .Select(s => new BotAttendanceDayDto
                {
                    DateJalali = ToJalali(s.ScheduledDate!.Value),
                    IsAttended = s.IsAttended
                })
                .ToList();

            if (days.Count == 0)
                continue;

            classes.Add(new BotAttendanceClassDto
            {
                UserCompanyServiceId = e.Id,
                ServiceName = e.CompanyService?.ServiceName?.Trim() is { Length: > 0 } n ? n : "کلاس",
                Days = days
            });
        }

        if (classes.Count == 0)
        {
            return new BotAttendanceStatusDto
            {
                Found = true,
                UserId = user.Id,
                FullName = fullName,
                Classes = [],
                Message = $"سلام {fullName}، تا امروز جلسه‌ای برای شما{(string.IsNullOrWhiteSpace(clubName) ? "" : $" در {clubName}")} ثبت نشده است."
            };
        }

        var message = BuildAttendanceMessage(fullName, clubName, classes);
        return new BotAttendanceStatusDto
        {
            Found = true,
            UserId = user.Id,
            FullName = fullName,
            Classes = classes,
            Message = message
        };
    }

    public static string BuildAttendanceMessage(string fullName, string? clubName, List<BotAttendanceClassDto> classes)
    {
        var club = string.IsNullOrWhiteSpace(clubName) ? "باشگاه" : clubName.Trim();
        var lines = new List<string>
        {
            $"سلام {fullName}، وضعیت حضور و غیاب شما در {club} (تا امروز):"
        };

        foreach (var c in classes)
        {
            lines.Add("");
            lines.Add($"📚 {c.ServiceName}");
            foreach (var d in c.Days)
            {
                var mark = d.IsAttended ? "✅ حاضر" : "❌ غایب";
                lines.Add($"• {d.DateJalali} — {mark}");
            }

            var present = c.Days.Count(x => x.IsAttended);
            var absent = c.Days.Count - present;
            lines.Add($"جمع: {present} حاضر / {absent} غایب");
        }

        return string.Join('\n', lines);
    }

    private static string ToJalali(DateOnly date)
    {
        var pc = new PersianCalendar();
        var dt = date.ToDateTime(TimeOnly.MinValue);
        return $"{pc.GetYear(dt):0000}/{pc.GetMonth(dt):00}/{pc.GetDayOfMonth(dt):00}";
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
                                 && x.StatusId == EnrollmentStatus.Active
                                 && (x.SessionsLeft ?? 0) > 0);

            var isOpen = AttendanceWindowHelper.IsOpen(targetDate, cls.StartTime, cls.EndTime, now);
            if (!isOpen)
                continue;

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
                IsAttendanceOpen = true,
                StatusMessage = "ثبت حضور فعال است"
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
                        && x.StatusId != EnrollmentStatus.Removed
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
