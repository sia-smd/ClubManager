using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class UnitService
{
    private readonly PoolManagerContext _db;

    public UnitService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<List<UnitListItemDto>> GetListAsync(int companyId)
    {
        var units = await _db.Units
            .Where(u => u.CompanyId == companyId)
            .OrderBy(u => u.Id)
            .ToListAsync();

        var userCounts = await _db.UserCompanies
            .Where(uc => uc.CompanyId == companyId && uc.IsActive)
            .GroupBy(uc => uc.UnitId)
            .Select(g => new { UnitId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UnitId, x => x.Count);

        var nameById = units.ToDictionary(u => u.Id, u => u.UnitName);

        return units.Select(u => new UnitListItemDto
        {
            Id = u.Id,
            UnitName = u.UnitName,
            ParentId = u.ParentId,
            ParentName = u.ParentId is int pid && nameById.TryGetValue(pid, out var pname) ? pname : null,
            IsActive = u.IsActive ?? true,
            UsersCount = userCounts.GetValueOrDefault(u.Id)
        }).ToList();
    }

    public async Task<UnitListItemDto> CreateAsync(UnitCreateDto dto, int companyId)
    {
        var name = dto.UnitName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("نام واحد الزامی است");

        if (await _db.Units.AnyAsync(u => u.CompanyId == companyId && u.UnitName == name))
            throw new InvalidOperationException("این نام واحد قبلاً ثبت شده است");

        await ValidateParentAsync(dto.ParentId, companyId, null);

        var nextId = (await _db.Units.MaxAsync(u => (int?)u.Id) ?? 0) + 1;

        var entity = new Unit
        {
            Id = nextId,
            UnitName = name,
            CompanyId = companyId,
            ParentId = dto.ParentId,
            IsActive = dto.IsActive
        };

        _db.Units.Add(entity);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            throw DbExceptionHelper.ToSaveException(ex);
        }

        return await MapItemAsync(entity, companyId);
    }

    public async Task<UnitListItemDto> UpdateAsync(UnitUpdateDto dto, int companyId)
    {
        if (dto.Id <= 0)
            throw new InvalidOperationException("واحد نامعتبر است");

        var name = dto.UnitName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("نام واحد الزامی است");

        var entity = await _db.Units
            .FirstOrDefaultAsync(u => u.Id == dto.Id && u.CompanyId == companyId)
            ?? throw new InvalidOperationException("واحد یافت نشد");

        if (await _db.Units.AnyAsync(u => u.CompanyId == companyId && u.Id != dto.Id && u.UnitName == name))
            throw new InvalidOperationException("این نام واحد قبلاً ثبت شده است");

        await ValidateParentAsync(dto.ParentId, companyId, dto.Id);

        entity.UnitName = name;
        entity.ParentId = dto.ParentId;
        entity.IsActive = dto.IsActive;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            throw DbExceptionHelper.ToSaveException(ex);
        }

        return await MapItemAsync(entity, companyId);
    }

    public async Task DeleteAsync(int id, int companyId)
    {
        if (id <= 0)
            throw new InvalidOperationException("واحد نامعتبر است");

        var entity = await _db.Units
            .FirstOrDefaultAsync(u => u.Id == id && u.CompanyId == companyId)
            ?? throw new InvalidOperationException("واحد یافت نشد");

        if (entity.IsActive == false)
            throw new InvalidOperationException("این واحد قبلاً غیرفعال شده است");

        entity.IsActive = false;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            throw DbExceptionHelper.ToSaveException(ex);
        }
    }

    private async Task ValidateParentAsync(int? parentId, int companyId, int? currentId)
    {
        if (parentId is null or <= 0) return;

        if (currentId is int cid && parentId == cid)
            throw new InvalidOperationException("واحد نمی‌تواند والد خودش باشد");

        var parentExists = await _db.Units.AnyAsync(u =>
            u.Id == parentId && u.CompanyId == companyId && (u.IsActive == null || u.IsActive == true));
        if (!parentExists)
            throw new InvalidOperationException("واحد والد انتخاب‌شده معتبر نیست");
    }

    private async Task<UnitListItemDto> MapItemAsync(Unit entity, int companyId)
    {
        string? parentName = null;
        if (entity.ParentId is int pid)
        {
            parentName = await _db.Units
                .Where(u => u.Id == pid)
                .Select(u => u.UnitName)
                .FirstOrDefaultAsync();
        }

        var usersCount = await _db.UserCompanies
            .CountAsync(uc => uc.CompanyId == companyId && uc.UnitId == entity.Id && uc.IsActive);

        return new UnitListItemDto
        {
            Id = entity.Id,
            UnitName = entity.UnitName,
            ParentId = entity.ParentId,
            ParentName = parentName,
            IsActive = entity.IsActive ?? true,
            UsersCount = usersCount
        };
    }
}
