using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class ClassScheduleService
{
    private readonly PoolManagerContext _db;
    private readonly ChatIntegrationService _chat;
    private readonly ILogger<ClassScheduleService>? _logger;

    public ClassScheduleService(
        PoolManagerContext db,
        ChatIntegrationService chat,
        ILogger<ClassScheduleService>? logger = null)
    {
        _db = db;
        _chat = chat;
        _logger = logger;
    }

    public async Task<List<StaffOptionDto>> GetStaffOptionsAsync(int companyId)
    {
        var teacherRoleIds = TeacherRoleHelper.GetTeacherRoleIds(await _db.Roles.AsNoTracking().ToListAsync());
        if (teacherRoleIds.Count == 0)
            return [];

        var links = await _db.UserCompanies
            .Include(x => x.User)
            .Where(x => x.CompanyId == companyId
                        && x.IsActive
                        && x.User.IsActive != false
                        && teacherRoleIds.Contains(x.RoleId))
            .OrderBy(x => x.User.FirstName)
            .ThenBy(x => x.User.LastName)
            .ToListAsync();

        return links.Select(x => new StaffOptionDto
            {
                Id = x.UserId,
                Name = BuildStaffDisplayName(x.User)
            })
            .ToList();
    }

    public async Task<ClassScheduleDto?> GetByCompanyServiceAsync(int companyServiceId, int companyId)
    {
        var schedule = await GetScheduleWithTeachersAsync(companyServiceId, companyId);
        return schedule is null ? null : await MapAsync(schedule);
    }

    public async Task<List<ClassTeacherItemDto>> GetTeachersAsync(int companyServiceId, int companyId)
    {
        var schedule = await GetScheduleWithTeachersAsync(companyServiceId, companyId);
        if (schedule is null) return [];
        return await MapTeachersAsync(schedule);
    }

    public async Task<ClassScheduleDto> SaveAsync(ClassScheduleSaveDto dto, int companyId)
    {
        if (dto.DaysOfWeek is null || dto.DaysOfWeek.Count == 0)
            throw new InvalidOperationException("حداقل یک روز هفته انتخاب کنید");

        await DatabaseSchemaInitializer.EnsureClassScheduleSchemaAsync(_db, _logger);

        var service = await _db.CompanyServices
            .FirstOrDefaultAsync(x => x.Id == dto.CompanyServiceId && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("پکیج یافت نشد");

        var schedule = await _db.ClassSchedules
            .Include(x => x.Days)
            .FirstOrDefaultAsync(x => x.CompanyServiceId == dto.CompanyServiceId);

        if (schedule is null)
        {
            schedule = new ClassSchedule { CompanyServiceId = dto.CompanyServiceId };
            _db.ClassSchedules.Add(schedule);
        }

        schedule.StartTime = ParseTime(dto.StartTime);
        schedule.EndTime = ParseTime(dto.EndTime);

        _db.ClassScheduleDays.RemoveRange(schedule.Days);
        foreach (var day in dto.DaysOfWeek.Distinct())
        {
            schedule.Days.Add(new ClassScheduleDay { DayOfWeek = day });
        }

        await SyncPendingSessionTimesAsync(dto.CompanyServiceId, schedule.StartTime, schedule.EndTime);
        await SaveChangesAsync();

        await _db.Entry(schedule).Collection(x => x.Days).LoadAsync();
        await _db.Entry(schedule).Collection(x => x.ClassTeachers).Query()
            .Include(t => t.User).LoadAsync();

        schedule.CompanyService = service;
        return await MapAsync(schedule);
    }

    public async Task<ClassTeacherItemDto> AddTeacherAsync(
        ClassTeacherAddRequestDto dto, int companyId, int byUserId)
    {
        await DatabaseSchemaInitializer.EnsureClassTeacherSchemaAsync(_db, _logger);

        var schedule = await GetScheduleWithTeachersAsync(dto.CompanyServiceId, companyId)
            ?? throw new InvalidOperationException("ابتدا پکیج و برنامه کلاس را ذخیره کنید");

        var teacherRoleIds = TeacherRoleHelper.GetTeacherRoleIds(await _db.Roles.AsNoTracking().ToListAsync());
        var isTeacher = teacherRoleIds.Count > 0 && await _db.UserCompanies
            .AnyAsync(x => x.CompanyId == companyId
                           && x.UserId == dto.UserId
                           && x.IsActive
                           && teacherRoleIds.Contains(x.RoleId));
        if (!isTeacher)
            throw new InvalidOperationException("استاد انتخاب‌شده معتبر نیست یا نقش مربی/استاد ندارد");

        var hasActive = await _db.ClassTeachers
            .AnyAsync(t => t.ClassScheduleId == schedule.Id
                           && t.UserId == dto.UserId
                           && t.EndDate == null);
        if (hasActive)
            throw new InvalidOperationException("این استاد هم‌اکنون فعال است. برای افزودن مجدد، ابتدا استاد قبلی را حذف کنید.");

        var addedByUserId = await ResolveAuditUserIdAsync(byUserId);
        var startDate = DateParseHelper.ParseToDateOnly(dto.StartDate);
        var teacher = new ClassTeacher
        {
            ClassScheduleId = schedule.Id,
            UserId = dto.UserId,
            StartDate = startDate,
            AddedAt = DateTime.Now,
            AddedByUserId = addedByUserId
        };
        _db.ClassTeachers.Add(teacher);
        await SaveChangesAsync();

        await _chat.OnTeacherAssignedAsync(schedule.CompanyServiceId, dto.UserId);

        await _db.Entry(teacher).Reference(t => t.User).LoadAsync();
        var sessions = await CountSessionsMarkedAsync(schedule.CompanyServiceId, teacher);
        return MapTeacher(teacher, sessions);
    }

    public async Task<ClassTeacherItemDto> RemoveTeacherAsync(
        ClassTeacherRemoveRequestDto dto, int companyId, int byUserId)
    {
        var teacher = await _db.ClassTeachers
            .Include(t => t.User)
            .Include(t => t.ClassSchedule).ThenInclude(s => s.CompanyService)
            .FirstOrDefaultAsync(t => t.Id == dto.ClassTeacherId
                                      && t.ClassSchedule.CompanyService.CompanyId == companyId)
            ?? throw new InvalidOperationException("استاد یافت نشد");

        if (teacher.EndDate is not null)
            throw new InvalidOperationException("این استاد قبلاً حذف شده است");

        var endDate = string.IsNullOrWhiteSpace(dto.EndDate)
            ? DateOnly.FromDateTime(DateTime.Today)
            : DateParseHelper.ParseToDateOnly(dto.EndDate);

        if (endDate < teacher.StartDate)
            throw new InvalidOperationException("تاریخ پایان نمی‌تواند قبل از تاریخ شروع باشد");

        teacher.EndDate = endDate;
        teacher.RemovedAt = DateTime.Now;
        teacher.RemovedByUserId = await ResolveAuditUserIdAsync(byUserId);
        await SaveChangesAsync();

        var sessions = await CountSessionsMarkedAsync(
            teacher.ClassSchedule.CompanyServiceId, teacher);
        return MapTeacher(teacher, sessions);
    }

    public async Task AddInitialTeachersAsync(
        int companyServiceId,
        IEnumerable<ClassTeacherAssignDto> teachers,
        int companyId,
        int byUserId)
    {
        await DatabaseSchemaInitializer.EnsureClassTeacherSchemaAsync(_db, _logger);

        var schedule = await _db.ClassSchedules
            .FirstOrDefaultAsync(s => s.CompanyServiceId == companyServiceId);
        if (schedule is null) return;

        var addedByUserId = await ResolveAuditUserIdAsync(byUserId);

        var teacherRoleIds = TeacherRoleHelper.GetTeacherRoleIds(await _db.Roles.AsNoTracking().ToListAsync());
        if (teacherRoleIds.Count == 0)
            return;

        foreach (var item in teachers)
        {
            var isTeacher = await _db.UserCompanies
                .AnyAsync(x => x.CompanyId == companyId
                               && x.UserId == item.UserId
                               && x.IsActive
                               && teacherRoleIds.Contains(x.RoleId));
            if (!isTeacher) continue;

            var hasActive = await _db.ClassTeachers
                .AnyAsync(t => t.ClassScheduleId == schedule.Id
                               && t.UserId == item.UserId
                               && t.EndDate == null);
            if (hasActive) continue;

            _db.ClassTeachers.Add(new ClassTeacher
            {
                ClassScheduleId = schedule.Id,
                UserId = item.UserId,
                StartDate = DateParseHelper.ParseToDateOnly(item.StartDate),
                AddedAt = DateTime.Now,
                AddedByUserId = addedByUserId
            });
        }

        await SaveChangesAsync();
    }

    public async Task<ClassSchedule?> GetScheduleEntityAsync(int companyServiceId)
    {
        try
        {
            return await _db.ClassSchedules
                .Include(x => x.Days)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.CompanyServiceId == companyServiceId);
        }
        catch
        {
            return null;
        }
    }

    private async Task<ClassSchedule?> GetScheduleWithTeachersAsync(int companyServiceId, int companyId) =>
        await _db.ClassSchedules
            .Include(x => x.Days)
            .Include(x => x.ClassTeachers).ThenInclude(t => t.User)
            .Include(x => x.CompanyService)
            .FirstOrDefaultAsync(x =>
                x.CompanyServiceId == companyServiceId && x.CompanyService.CompanyId == companyId);

    private async Task<ClassScheduleDto> MapAsync(ClassSchedule schedule)
    {
        var teachers = await MapTeachersAsync(schedule);
        var active = teachers.Where(t => t.IsActive).ToList();

        var dayNames = schedule.Days
            .OrderBy(d => d.DayOfWeek)
            .Select(d => JalaliDateHelper.DayOfWeekFarsi((DayOfWeek)d.DayOfWeek))
            .ToList();

        return new ClassScheduleDto
        {
            Id = schedule.Id,
            CompanyServiceId = schedule.CompanyServiceId,
            DaysOfWeek = schedule.Days.Select(d => d.DayOfWeek).OrderBy(x => x).ToList(),
            DaysOfWeekNames = dayNames,
            DaysLabel = string.Join("، ", dayNames),
            StartTime = schedule.StartTime.ToString(@"hh\:mm"),
            EndTime = schedule.EndTime.ToString(@"hh\:mm"),
            TeacherUserIds = active.Select(t => t.UserId).ToList(),
            TeacherNames = active.Select(t => t.TeacherName).Where(n => n.Length > 0).ToList(),
            Teachers = teachers
        };
    }

    private async Task<List<ClassTeacherItemDto>> MapTeachersAsync(ClassSchedule schedule)
    {
        var companyServiceId = schedule.CompanyServiceId;
        var result = new List<ClassTeacherItemDto>();

        foreach (var teacher in schedule.ClassTeachers.OrderByDescending(t => t.EndDate == null)
                     .ThenByDescending(t => t.StartDate))
        {
            var sessions = 0;
            try
            {
                sessions = await CountSessionsMarkedAsync(companyServiceId, teacher);
            }
            catch
            {
                sessions = 0;
            }
            result.Add(MapTeacher(teacher, sessions));
        }

        return result;
    }

    private async Task<int> CountSessionsMarkedAsync(int companyServiceId, ClassTeacher teacher)
    {
        var end = teacher.EndDate ?? DateOnly.FromDateTime(DateTime.Today.AddYears(TeacherAssignmentDefaults.OpenEndedHorizonYears));
        return await _db.UserSessions
            .AsNoTracking()
            .Where(s => s.MarkedByUserId == teacher.UserId
                        && s.IsAttended
                        && s.ScheduledDate >= teacher.StartDate
                        && s.ScheduledDate <= end
                        && s.UserCompanyService.CompanyServiceId == companyServiceId)
            .CountAsync();
    }

    private static ClassTeacherItemDto MapTeacher(ClassTeacher teacher, int sessionsMarked) => new()
    {
        Id = teacher.Id,
        UserId = teacher.UserId,
        TeacherName = ((teacher.User.FirstName ?? "") + " " + (teacher.User.LastName ?? "")).Trim(),
        StartDate = teacher.StartDate.ToString("yyyy-MM-dd"),
        EndDate = teacher.EndDate?.ToString("yyyy-MM-dd"),
        IsActive = teacher.EndDate is null,
        SessionsMarked = sessionsMarked,
        AddedAt = teacher.AddedAt.ToString("yyyy-MM-ddTHH:mm:ss"),
        RemovedAt = teacher.RemovedAt?.ToString("yyyy-MM-ddTHH:mm:ss")
    };

    private static TimeSpan ParseTime(string value) =>
        TimeSpan.TryParse(value, out var time) ? time : throw new InvalidOperationException("ساعت نامعتبر است");

    private static string BuildStaffDisplayName(User user)
    {
        var displayName = string.Join(" ",
            new[] { user.FirstName, user.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));

        if (!string.IsNullOrWhiteSpace(displayName))
            return displayName.Trim();

        if (!string.IsNullOrWhiteSpace(user.Mobile))
            return user.Mobile.Trim();

        if (!string.IsNullOrWhiteSpace(user.Username))
            return user.Username.Trim();

        return $"کاربر {user.Id}";
    }

    private async Task SyncPendingSessionTimesAsync(int companyServiceId, TimeSpan startTime, TimeSpan endTime)
    {
        var sessions = await _db.UserSessions
            .Where(s => !s.IsAttended
                        && s.UserCompanyService.CompanyServiceId == companyServiceId
                        && !EnrollmentStatus.IsRemoved(s.UserCompanyService.StatusId))
            .ToListAsync();

        foreach (var session in sessions)
        {
            session.StartTime = startTime;
            session.EndTime = endTime;
        }
    }

    private async Task<int?> ResolveAuditUserIdAsync(int userId) =>
        await _db.Users.AnyAsync(u => u.Id == userId) ? userId : null;

    private async Task SaveChangesAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            throw DbExceptionHelper.ToSaveException(ex);
        }
    }
}
