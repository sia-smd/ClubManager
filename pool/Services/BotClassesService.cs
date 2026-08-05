using System.Globalization;
using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

/// <summary>کلاس‌های من و کلاس‌های قابل ثبت‌نام — برای ربات.</summary>
public class BotClassesService
{
    private readonly PoolManagerContext _db;
    private readonly MemberClassesService _memberClasses;

    public BotClassesService(PoolManagerContext db, MemberClassesService memberClasses)
    {
        _db = db;
        _memberClasses = memberClasses;
    }

    public async Task<BotMyClassesStatusDto> GetMyClassesByMobileAsync(int companyId, string? mobile)
    {
        var resolved = await ResolveMemberAsync(companyId, mobile);
        if (resolved.Error is not null)
            return new BotMyClassesStatusDto { Found = false, Message = resolved.Error };

        var userId = resolved.Member!.Value.UserId;
        var fullName = resolved.Member.Value.FullName;
        var clubName = resolved.Member.Value.ClubName;
        var enrollments = await _memberClasses.GetMyEnrollmentsAsync(userId, companyId);
        var todayDow = (int)DateTime.Today.DayOfWeek;

        var scheduleToday = await _db.UserCompanyServices
            .AsNoTracking()
            .Where(e => e.UserId == userId
                        && e.CompanyService.CompanyId == companyId
                        && e.StatusId != EnrollmentStatus.Removed
                        && e.CompanyService.ClassSchedule != null
                        && e.CompanyService.ClassSchedule.Days.Any(d => d.DayOfWeek == todayDow))
            .Select(e => e.Id)
            .ToListAsync();
        var todayIds = scheduleToday.ToHashSet();

        var items = enrollments.Select(e => new BotMyClassItemDto
        {
            UserCompanyServiceId = e.UserCompanyServiceId,
            ServiceName = e.ServiceName,
            DaysLabel = e.DaysLabel,
            StartTime = e.StartTime,
            EndTime = e.EndTime,
            Teachers = e.Teachers,
            SessionsBuy = e.SessionsBuy,
            SessionsLeft = e.SessionsLeft,
            AttendedSessions = e.AttendedSessions,
            IsOpenAccess = e.IsOpenAccess,
            IsToday = todayIds.Contains(e.UserCompanyServiceId) && !e.IsOpenAccess,
            Status = e.Status,
            FinalPrice = e.FinalPrice,
            DebtAmount = e.DebtAmount,
            MembershipStartJalali = ToJalali(e.MembershipStart),
            MembershipEndJalali = ToJalali(e.MembershipEnd)
        }).ToList();

        if (items.Count == 0)
        {
            return new BotMyClassesStatusDto
            {
                Found = true,
                UserId = userId,
                FullName = fullName,
                Classes = [],
                Message = $"سلام {fullName}، در حال حاضر کلاسی برای شما{(string.IsNullOrWhiteSpace(clubName) ? "" : $" در {clubName}")} ثبت نشده است."
            };
        }

        return new BotMyClassesStatusDto
        {
            Found = true,
            UserId = userId,
            FullName = fullName,
            Classes = items,
            Message = BuildMyClassesMessage(fullName, clubName, items)
        };
    }

    public async Task<BotAvailableClassesStatusDto> GetAvailableClassesAsync(int companyId)
    {
        var clubName = await _db.Companies.AsNoTracking()
            .Where(c => c.Id == companyId)
            .Select(c => c.CompanyName)
            .FirstOrDefaultAsync();

        var services = await _db.CompanyServices
            .AsNoTracking()
            .Include(s => s.ClassSchedule)!.ThenInclude(cs => cs.Days)
            .Include(s => s.ClassSchedule)!.ThenInclude(cs => cs.ClassTeachers).ThenInclude(t => t.User)
            .Where(s => s.CompanyId == companyId
                        && s.IsActive == true
                        && ((s.Session ?? 0) > 0 || (s.DurationDays ?? 0) > 0))
            .OrderBy(s => s.ServiceName)
            .ToListAsync();

        var items = services.Select(MapAvailable).ToList();
        if (items.Count == 0)
        {
            return new BotAvailableClassesStatusDto
            {
                Found = true,
                Classes = [],
                Message = $"در حال حاضر کلاسی برای ثبت‌نام{(string.IsNullOrWhiteSpace(clubName) ? "" : $" در {clubName}")} فعال نیست."
            };
        }

        return new BotAvailableClassesStatusDto
        {
            Found = true,
            Classes = items,
            Message = BuildAvailableClassesMessage(clubName, items)
        };
    }

    private static BotAvailableClassItemDto MapAvailable(CompanyService service)
    {
        var isOpenAccess = PackageTypeHelper.IsOpenAccess(service);
        var schedule = service.ClassSchedule;
        var dayNames = schedule?.Days
            .OrderBy(d => d.DayOfWeek)
            .Select(d => JalaliDateHelper.DayOfWeekFarsi((DayOfWeek)d.DayOfWeek))
            .ToList() ?? [];

        var teachers = schedule?.ClassTeachers
            .Where(t => t.EndDate == null)
            .Select(t => ((t.User.FirstName ?? "") + " " + (t.User.LastName ?? "")).Trim())
            .Where(n => n.Length > 0)
            .ToList() ?? [];

        var packageSessions = service.Session ?? 0;
        var remaining = packageSessions;
        if (!isOpenAccess && packageSessions > 0)
        {
            var classDays = schedule?.Days
                .Select(d => (DayOfWeek)d.DayOfWeek)
                .Distinct()
                .ToList() ?? [];
            var planned = SessionScheduleHelper.BuildSessionDates(service.StartDate, packageSessions, classDays);
            var today = DateOnly.FromDateTime(DateTime.Today);
            remaining = planned.Count(d => d >= today);
        }

        return new BotAvailableClassItemDto
        {
            CompanyServiceId = service.Id,
            ServiceName = service.ServiceName,
            DaysLabel = isOpenAccess
                ? $"عضویت {service.DurationDays} روزه"
                : dayNames.Count > 0 ? string.Join("، ", dayNames) : "بدون برنامه",
            StartTime = isOpenAccess
                ? "دسترسی آزاد"
                : schedule is null ? "—" : schedule.StartTime.ToString(@"hh\:mm"),
            EndTime = isOpenAccess
                ? ""
                : schedule is null ? "—" : schedule.EndTime.ToString(@"hh\:mm"),
            Teachers = isOpenAccess
                ? "—"
                : teachers.Count > 0 ? string.Join("، ", teachers) : "—",
            PackageSessions = packageSessions,
            SessionsRemaining = remaining,
            PackageDurationDays = service.DurationDays ?? 0,
            PackagePrice = service.Price,
            IsOpenAccess = isOpenAccess,
            StartDateJalali = ToJalali(service.StartDate),
            EndDateJalali = ToJalali(service.EndDate),
            Description = string.IsNullOrWhiteSpace(service.Description) ? null : service.Description.Trim()
        };
    }

    public static string BuildMyClassesMessage(string fullName, string? clubName, List<BotMyClassItemDto> classes)
    {
        var club = string.IsNullOrWhiteSpace(clubName) ? "باشگاه" : clubName.Trim();
        var lines = new List<string>
        {
            $"سلام {fullName}، کلاس‌های شما در {club}:"
        };

        var today = classes.Where(c => c.IsToday).ToList();
        var others = classes.Where(c => !c.IsToday).ToList();

        if (today.Count > 0)
        {
            lines.Add("");
            lines.Add("📅 کلاس‌های امروز");
            foreach (var c in today)
                lines.AddRange(FormatMyClassBlock(c, highlightToday: true));
        }

        if (others.Count > 0)
        {
            lines.Add("");
            lines.Add(today.Count > 0 ? "📚 سایر کلاس‌ها" : "📚 کلاس‌ها");
            foreach (var c in others)
                lines.AddRange(FormatMyClassBlock(c, highlightToday: false));
        }

        return string.Join('\n', lines);
    }

    private static IEnumerable<string> FormatMyClassBlock(BotMyClassItemDto c, bool highlightToday)
    {
        var title = highlightToday ? $"⭐ {c.ServiceName}" : $"• {c.ServiceName}";
        yield return "";
        yield return title;
        yield return $"  وضعیت: {c.Status}";
        if (!string.IsNullOrWhiteSpace(c.MembershipStartJalali))
            yield return $"  شروع: {c.MembershipStartJalali}";

        if (c.IsOpenAccess)
        {
            if (!string.IsNullOrWhiteSpace(c.MembershipEndJalali))
                yield return $"  پایان: {c.MembershipEndJalali}";
            yield return $"  نوع: {c.DaysLabel}";
        }
        else
        {
            yield return $"  روزها: {c.DaysLabel}";
            var time = string.IsNullOrWhiteSpace(c.EndTime) ? c.StartTime : $"{c.StartTime} تا {c.EndTime}";
            yield return $"  ساعت: {time}";
            yield return $"  جلسات: {c.SessionsBuy} کل — {c.AttendedSessions} حضور — {c.SessionsLeft} باقی‌مانده";
        }

        yield return $"  استاد: {c.Teachers}";
        yield return $"  قیمت: {c.FinalPrice:N0} ریال";
        if (c.DebtAmount > 0)
            yield return $"  بدهی: {c.DebtAmount:N0} ریال";
    }

    public static string BuildAvailableClassesMessage(string? clubName, List<BotAvailableClassItemDto> classes)
    {
        var club = string.IsNullOrWhiteSpace(clubName) ? "باشگاه" : clubName.Trim();
        var lines = new List<string>
        {
            $"کلاس‌های قابل ثبت‌نام در {club}:",
            "(برای ثبت‌نام به پذیرش باشگاه مراجعه کنید)"
        };

        foreach (var c in classes)
        {
            lines.Add("");
            lines.Add($"📚 {c.ServiceName}");
            if (!string.IsNullOrWhiteSpace(c.StartDateJalali))
                lines.Add($"  شروع پکیج: {c.StartDateJalali}");
            if (c.IsOpenAccess)
            {
                lines.Add($"  مدت: {c.PackageDurationDays} روز");
                lines.Add($"  نوع: دسترسی آزاد");
            }
            else
            {
                lines.Add($"  روزها: {c.DaysLabel}");
                var time = string.IsNullOrWhiteSpace(c.EndTime) ? c.StartTime : $"{c.StartTime} تا {c.EndTime}";
                lines.Add($"  ساعت: {time}");
                lines.Add($"  جلسات کل: {c.PackageSessions}");
                lines.Add($"  جلسات باقی‌مانده از برنامه: {c.SessionsRemaining}");
                lines.Add($"  استاد: {c.Teachers}");
            }

            lines.Add($"  قیمت: {c.PackagePrice:N0} ریال");
            if (!string.IsNullOrWhiteSpace(c.Description))
                lines.Add($"  توضیحات: {c.Description}");
        }

        return string.Join('\n', lines);
    }

    private async Task<(string? Error, (int UserId, string FullName, string? ClubName)? Member)> ResolveMemberAsync(
        int companyId, string? mobile)
    {
        var normalized = LoginIdentifierNormalizer.Normalize(mobile);
        if (!LoginIdentifierNormalizer.IsValidMobile(normalized))
            return ("شماره موبایل معتبر نیست. لطفاً با /link شماره صحیح را ثبت کنید.", null);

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
                return ("با این شماره در باشگاه عضوی پیدا نشد. اگر عضو هستید، همان موبایل ثبت‌نام را بفرستید.", null);
            user = match;
        }

        var fullName = ((user.FirstName ?? "") + " " + (user.LastName ?? "")).Trim();
        if (string.IsNullOrWhiteSpace(fullName))
            fullName = "عضو گرامی";

        return (null, (user.Id, fullName, clubName));
    }

    private static string? ToJalali(string? isoDate)
    {
        if (string.IsNullOrWhiteSpace(isoDate))
            return null;
        if (DateOnly.TryParse(isoDate, out var d))
            return ToJalali(d);
        if (DateTime.TryParse(isoDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return ToJalali(DateOnly.FromDateTime(dt));
        return isoDate;
    }

    private static string ToJalali(DateOnly date)
    {
        var pc = new PersianCalendar();
        var dt = date.ToDateTime(TimeOnly.MinValue);
        return $"{pc.GetYear(dt):0000}/{pc.GetMonth(dt):00}/{pc.GetDayOfMonth(dt):00}";
    }
}
