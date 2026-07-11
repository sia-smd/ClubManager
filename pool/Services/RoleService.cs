using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class RoleService
{
    private readonly PoolManagerContext _db;

    public RoleService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<List<RoleListItemDto>> GetListAsync(int companyId)
    {
        var roles = await _db.Roles
            .OrderBy(r => r.Id)
            .ToListAsync();

        var userCounts = await _db.UserCompanies
            .Where(uc => uc.CompanyId == companyId && uc.IsActive)
            .GroupBy(uc => uc.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleId, x => x.Count);

        return roles.Select(r => new RoleListItemDto
        {
            Id = r.Id,
            FarsiName = r.FarsiName ?? r.RoleName,
            UsersCount = userCounts.GetValueOrDefault(r.Id),
            IsActive = r.IsActive ?? true
        }).ToList();
    }

    public async Task<RoleListItemDto> CreateAsync(RoleCreateDto dto)
    {
        var name = dto.FarsiName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("نام نقش الزامی است");

        if (await _db.Roles.AnyAsync(r => r.FarsiName == name || r.RoleName == name))
            throw new InvalidOperationException("این نقش قبلاً ثبت شده است");

        var nextId = (await _db.Roles.MaxAsync(r => (int?)r.Id) ?? 0) + 1;

        var entity = new Role
        {
            Id = nextId,
            FarsiName = name,
            RoleName = name,
            IsActive = true
        };

        _db.Roles.Add(entity);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            throw DbExceptionHelper.ToSaveException(ex);
        }

        return new RoleListItemDto
        {
            Id = entity.Id,
            FarsiName = entity.FarsiName,
            UsersCount = 0,
            IsActive = entity.IsActive ?? true
        };
    }

    public async Task<RoleListItemDto> UpdateAsync(RoleUpdateDto dto, int companyId)
    {
        if (dto.Id <= 0)
            throw new InvalidOperationException("نقش نامعتبر است");

        var name = dto.FarsiName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("نام نقش الزامی است");

        var entity = await _db.Roles.FindAsync(dto.Id)
            ?? throw new InvalidOperationException("نقش یافت نشد");

        if (await _db.Roles.AnyAsync(r => r.Id != dto.Id && (r.FarsiName == name || r.RoleName == name)))
            throw new InvalidOperationException("این نقش قبلاً ثبت شده است");

        entity.FarsiName = name;
        entity.RoleName = name;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            throw DbExceptionHelper.ToSaveException(ex);
        }

        var usersCount = await _db.UserCompanies
            .CountAsync(uc => uc.CompanyId == companyId && uc.RoleId == entity.Id && uc.IsActive);

        return new RoleListItemDto
        {
            Id = entity.Id,
            FarsiName = entity.FarsiName,
            UsersCount = usersCount,
            IsActive = entity.IsActive ?? true
        };
    }

    public async Task DeleteAsync(int id)
    {
        if (id <= 0)
            throw new InvalidOperationException("نقش نامعتبر است");

        var entity = await _db.Roles.FindAsync(id)
            ?? throw new InvalidOperationException("نقش یافت نشد");

        if (entity.IsActive == false)
            throw new InvalidOperationException("این نقش قبلاً غیرفعال شده است");

        entity.IsActive = false;
        await _db.SaveChangesAsync();
    }

    public async Task SetActiveAsync(int id, bool isActive)
    {
        if (id <= 0)
            throw new InvalidOperationException("شناسه نامعتبر است");

        var entity = await _db.Roles.FindAsync(id)
            ?? throw new InvalidOperationException("نقش یافت نشد");

        entity.IsActive = isActive;
        await _db.SaveChangesAsync();
    }
}
