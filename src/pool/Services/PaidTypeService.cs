using Microsoft.EntityFrameworkCore;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class PaidTypeService
{
    private readonly PoolManagerContext _db;

    public PaidTypeService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<List<PaidTypeDto>> GetListAsync(int companyId, bool activeOnly)
    {
        var query = _db.PaidTypes.Where(x => x.CompanyId == companyId);
        if (activeOnly)
            query = query.Where(x => x.IsActive);

        return await query
            .OrderBy(x => x.Id)
            .Select(x => new PaidTypeDto
            {
                Id = x.Id,
                PaidTypeName = x.PaidTypeName,
                CompanyId = x.CompanyId,
                IsActive = x.IsActive
            })
            .ToListAsync();
    }

    public async Task<PaidTypeDto?> GetByIdAsync(int id, int companyId) =>
        await _db.PaidTypes
            .Where(x => x.Id == id && x.CompanyId == companyId)
            .Select(x => new PaidTypeDto
            {
                Id = x.Id,
                PaidTypeName = x.PaidTypeName,
                CompanyId = x.CompanyId,
                IsActive = x.IsActive
            })
            .FirstOrDefaultAsync();

    public async Task<PaidTypeDto> CreateAsync(PaidTypeCreateDto dto, int companyId)
    {
        var entity = new PaidType
        {
            PaidTypeName = dto.PaidTypeName.Trim(),
            CompanyId = companyId,
            IsActive = dto.IsActive
        };
        _db.PaidTypes.Add(entity);
        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task<PaidTypeDto> UpdateAsync(PaidTypeUpdateDto dto, int companyId)
    {
        var entity = await _db.PaidTypes
            .FirstOrDefaultAsync(x => x.Id == dto.Id && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("روش پرداخت یافت نشد");

        entity.PaidTypeName = dto.PaidTypeName.Trim();
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task DeleteAsync(int id, int companyId)
    {
        var entity = await _db.PaidTypes
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("روش پرداخت یافت نشد");

        entity.IsActive = false;
        await _db.SaveChangesAsync();
    }

    private static PaidTypeDto Map(PaidType entity) => new()
    {
        Id = entity.Id,
        PaidTypeName = entity.PaidTypeName,
        CompanyId = entity.CompanyId,
        IsActive = entity.IsActive
    };
}
