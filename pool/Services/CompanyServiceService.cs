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
                Description = x.Description,
                IsActive = x.IsActive ?? false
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
        ValidateSchedule(dto);

        var entity = new CompanyService
        {
            CompanyId = companyId,
            ServiceName = dto.ServiceName.Trim(),
            Price = dto.Price,
            Session = dto.Session,
            DurationDays = dto.DurationDays,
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
        ValidateSchedule(dto);

        var entity = await _db.CompanyServices
            .FirstOrDefaultAsync(x => x.Id == dto.Id && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("پکیج یافت نشد");

        entity.ServiceName = dto.ServiceName.Trim();
        entity.Price = dto.Price;
        entity.Session = dto.Session;
        entity.DurationDays = dto.DurationDays;
        entity.Description = dto.Description?.Trim();
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        await SaveScheduleIfNeededAsync(entity.Id, dto, companyId, byUserId);

        if (string.IsNullOrWhiteSpace(entity.ChatGroupId))
        {
            var teacherUserIds = dto.Teachers?.Select(t => t.UserId).Distinct().ToList();
            await _chat.OnPackageCreatedAsync(entity.Id, companyId, byUserId, teacherUserIds);
        }

        return Map(entity);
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

    private static CompanyServiceDto Map(CompanyService entity) => new()
    {
        Id = entity.Id,
        CompanyId = entity.CompanyId,
        ServiceName = entity.ServiceName,
        Price = entity.Price,
        Session = entity.Session,
        DurationDays = entity.DurationDays,
        Description = entity.Description,
        IsActive = entity.IsActive ?? false
    };
}
