using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class CompanyServiceService
{
    private readonly PoolManagerContext _db;
    private readonly ClassScheduleService _scheduleService;
    private readonly ChatIntegrationService _chat;

    public CompanyServiceService(
        PoolManagerContext db,
        ClassScheduleService scheduleService,
        ChatIntegrationService chat)
    {
        _db = db;
        _scheduleService = scheduleService;
        _chat = chat;
    }

    public async Task<List<CompanyServiceDto>> GetListAsync(int companyId, bool activeOnly)
    {
        var query = _db.CompanyServices.Where(x => x.CompanyId == companyId);
        if (activeOnly)
            query = query.Where(x => x.IsActive == true);

        return await query
            .OrderByDescending(x => x.Id)
            .Select(x => new CompanyServiceDto
            {
                Id = x.Id,
                CompanyId = x.CompanyId,
                ServiceName = x.ServiceName,
                Price = x.Price,
                Session = x.Session,
                DurationDays = x.DurationDays,
                StartDate = x.StartDate.ToString("yyyy-MM-dd"),
                EndDate = x.EndDate.ToString("yyyy-MM-dd"),
                Description = x.Description,
                IsActive = x.IsActive ?? false,
                IsStructureLocked = x.UserCompanyServices.Any()
                    && x.ClassSchedule != null
                    && x.ClassSchedule.Days.Any()
            })
            .ToListAsync();
    }

    public async Task<List<CompanyServiceOptionDto>> GetActiveOptionsAsync(int companyId) =>
        await _db.CompanyServices
            .Where(x => x.CompanyId == companyId && x.IsActive == true)
            .OrderBy(x => x.ServiceName)
            .Select(x => new CompanyServiceOptionDto
            {
                Id = x.Id,
                ServiceName = x.ServiceName,
                Price = x.Price,
                Session = x.Session,
                DurationDays = x.DurationDays
            })
            .ToListAsync();

    public async Task<CompanyServiceDto> CreateAsync(CompanyServiceCreateDto dto, int companyId, int byUserId)
    {
        ValidatePackage(dto);
        var (startDate, endDate, durationDays) = ResolveDates(dto);

        var entity = new CompanyService
        {
            CompanyId = companyId,
            ServiceName = dto.ServiceName.Trim(),
            Price = dto.Price,
            Session = dto.Session,
            DurationDays = durationDays,
            StartDate = startDate,
            EndDate = endDate,
            Description = dto.Description?.Trim(),
            IsActive = dto.IsActive,
            CreatedAt = DateTime.Now
        };
        _db.CompanyServices.Add(entity);
        await _db.SaveChangesAsync();

        await SaveScheduleIfNeededAsync(entity.Id, dto, companyId, byUserId);

        var teacherUserIds = dto.Teachers?.Select(t => t.UserId).Distinct().ToList();
        await _chat.OnPackageCreatedAsync(entity.Id, companyId, byUserId, teacherUserIds);
        return Map(entity);
    }

    public async Task<CompanyServiceDto> UpdateAsync(CompanyServiceUpdateDto dto, int companyId, int byUserId)
    {
        var entity = await _db.CompanyServices
            .Include(x => x.ClassSchedule)!.ThenInclude(s => s!.Days)
            .Include(x => x.UserCompanyServices)
            .FirstOrDefaultAsync(x => x.Id == dto.Id && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("پکیج یافت نشد");

        var isLocked = IsStructureLocked(entity);

        if (string.IsNullOrWhiteSpace(dto.ServiceName))
            throw new InvalidOperationException("نام پکیج الزامی است");
        if (dto.Price <= 0)
            throw new InvalidOperationException("قیمت پکیج باید بزرگ‌تر از صفر باشد");

        entity.ServiceName = dto.ServiceName.Trim();
        entity.Price = dto.Price;

        if (isLocked)
        {
            await _db.SaveChangesAsync();
            return Map(entity, isLocked: true);
        }

        ValidatePackage(dto);
        var (startDate, endDate, durationDays) = ResolveDates(dto);

        entity.Session = dto.Session;
        entity.DurationDays = durationDays;
        entity.StartDate = startDate;
        entity.EndDate = endDate;
        entity.Description = dto.Description?.Trim();
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        await SaveScheduleIfNeededAsync(entity.Id, dto, companyId, byUserId);

        if (string.IsNullOrWhiteSpace(entity.ChatGroupId))
        {
            var teacherUserIds = dto.Teachers?.Select(t => t.UserId).Distinct().ToList();
            await _chat.OnPackageCreatedAsync(entity.Id, companyId, byUserId, teacherUserIds);
        }

        return Map(entity, isLocked: false);
    }

    public async Task EnsureScheduleEditableAsync(int companyServiceId, int companyId)
    {
        var entity = await _db.CompanyServices
            .Include(x => x.ClassSchedule)!.ThenInclude(s => s!.Days)
            .Include(x => x.UserCompanyServices)
            .FirstOrDefaultAsync(x => x.Id == companyServiceId && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("پکیج یافت نشد");

        if (IsStructureLocked(entity))
            throw new InvalidOperationException("این پکیج خریدار دارد؛ روزها و ساعت برگزاری قابل تغییر نیست");
    }

    public async Task DeleteAsync(int id, int companyId)
    {
        var entity = await _db.CompanyServices
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("پکیج یافت نشد");

        if (entity.IsActive == false)
            throw new InvalidOperationException("این پکیج قبلاً غیرفعال شده است");

        entity.IsActive = false;

        var openChatJobs = await _db.ChatSyncJobs
            .Where(j => j.JobType == ChatSyncJobTypes.PackageGroup && j.EntityId == id && j.Status != ChatSyncJobStatus.Completed)
            .ToListAsync();
        if (openChatJobs.Count > 0)
        {
            var now = DateTime.Now;
            foreach (var job in openChatJobs)
            {
                job.Status = ChatSyncJobStatus.Completed;
                job.CompletedAt = now;
                job.NextAttemptAt = null;
                job.LastError = null;
                job.UpdatedAt = now;
            }
        }

        await _db.SaveChangesAsync();
    }

    public async Task SetActiveAsync(int id, int companyId, bool isActive)
    {
        var entity = await _db.CompanyServices
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("پکیج یافت نشد");

        entity.IsActive = isActive;
        await _db.SaveChangesAsync();
    }

    private static bool IsStructureLocked(CompanyService entity) =>
        entity.UserCompanyServices.Count > 0
        && entity.ClassSchedule?.Days.Count > 0;

    private static void ValidatePackage(CompanyServiceCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.ServiceName))
            throw new InvalidOperationException("نام پکیج الزامی است");
        if (dto.Price <= 0)
            throw new InvalidOperationException("قیمت پکیج باید بزرگ‌تر از صفر باشد");
        if (string.IsNullOrWhiteSpace(dto.StartDate))
            throw new InvalidOperationException("تاریخ شروع پکیج الزامی است");

        var sessionCount = dto.Session ?? 0;
        if (sessionCount > 0)
        {
            ValidateSchedule(dto);
            return;
        }

        if ((dto.DurationDays ?? 0) <= 0)
            throw new InvalidOperationException("تعداد روز استفاده الزامی است");
        if (string.IsNullOrWhiteSpace(dto.EndDate))
            throw new InvalidOperationException("تاریخ پایان پکیج الزامی است");
    }

    private static (DateOnly Start, DateOnly End, int DurationDays) ResolveDates(CompanyServiceCreateDto dto)
    {
        var start = DateParseHelper.ParseToDateOnly(dto.StartDate);
        var sessionCount = dto.Session ?? 0;

        // پکیج جلسه‌ای: پایان = تاریخ آخرین جلسه (بر اساس روزهای برگزاری)
        if (sessionCount > 0)
        {
            var classDays = (dto.DaysOfWeek ?? [])
                .Distinct()
                .Select(d => (DayOfWeek)d)
                .ToList();
            if (classDays.Count == 0)
                throw new InvalidOperationException("برای پکیج جلسه‌ای، روزهای برگزاری کلاس را انتخاب کنید");

            var planned = SessionScheduleHelper.BuildSessionDates(start, sessionCount, classDays);
            if (planned.Count == 0)
                throw new InvalidOperationException("امکان محاسبه تاریخ پایان از روی جلسات وجود ندارد");

            var end = planned[^1];
            var durationDays = Math.Max(1, end.DayNumber - start.DayNumber);
            return (start, end, durationDays);
        }

        var durationDaysFallback = dto.DurationDays ?? 0;
        if (durationDaysFallback > 0)
        {
            var end = start.AddDays(durationDaysFallback);
            return (start, end, durationDaysFallback);
        }

        var parsedEnd = DateParseHelper.ParseToDateOnly(dto.EndDate, start);
        if (parsedEnd < start)
            throw new InvalidOperationException("تاریخ پایان باید بعد از تاریخ شروع باشد");

        return (start, parsedEnd, Math.Max(1, parsedEnd.DayNumber - start.DayNumber));
    }

    private static void ValidateSchedule(CompanyServiceCreateDto dto)
    {
        if ((dto.Session ?? 0) <= 0) return;
        if (dto.DaysOfWeek is null || dto.DaysOfWeek.Count == 0)
            throw new InvalidOperationException("برای پکیج جلسه‌ای، روزهای برگزاری کلاس را انتخاب کنید");
        if (string.IsNullOrWhiteSpace(dto.ClassStartTime) || string.IsNullOrWhiteSpace(dto.ClassEndTime))
            throw new InvalidOperationException("ساعت شروع و پایان کلاس الزامی است");
    }

    private async Task SaveScheduleIfNeededAsync(
        int companyServiceId, CompanyServiceCreateDto dto, int companyId, int byUserId)
    {
        if ((dto.Session ?? 0) <= 0) return;

        await _scheduleService.SaveAsync(new ClassScheduleSaveDto
        {
            CompanyServiceId = companyServiceId,
            DaysOfWeek = dto.DaysOfWeek ?? [],
            StartTime = dto.ClassStartTime ?? ClassScheduleDefaults.StartTimeText,
            EndTime = dto.ClassEndTime ?? ClassScheduleDefaults.EndTimeText
        }, companyId);

        if (dto.Teachers is { Count: > 0 })
        {
            await _scheduleService.AddInitialTeachersAsync(
                companyServiceId, dto.Teachers, companyId, byUserId);
        }
    }

    private static CompanyServiceDto Map(CompanyService entity, bool? isLocked = null) => new()
    {
        Id = entity.Id,
        CompanyId = entity.CompanyId,
        ServiceName = entity.ServiceName,
        Price = entity.Price,
        Session = entity.Session,
        DurationDays = entity.DurationDays,
        StartDate = entity.StartDate.ToString("yyyy-MM-dd"),
        EndDate = entity.EndDate.ToString("yyyy-MM-dd"),
        Description = entity.Description,
        IsActive = entity.IsActive ?? false,
        IsStructureLocked = isLocked ?? IsStructureLocked(entity)
    };
}
