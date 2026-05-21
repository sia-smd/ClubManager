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

    public async Task<List<PaidTypeDto>> GetListAsync(bool activeOnly)
    {
        var query = _db.PaidTypes.AsQueryable();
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

    public async Task<PaidTypeDto?> GetByIdAsync(int id) =>
        await _db.PaidTypes
            .Where(x => x.Id == id)
            .Select(x => new PaidTypeDto
            {
                Id = x.Id,
                PaidTypeName = x.PaidTypeName,
                CompanyId = x.CompanyId,
                IsActive = x.IsActive
            })
            .FirstOrDefaultAsync();

    public async Task<PaidTypeDto> CreateAsync(PaidTypeCreateDto dto)
    {
        var entity = new PaidType
        {
            PaidTypeName = dto.PaidTypeName.Trim(),
            CompanyId = dto.CompanyId,
            IsActive = dto.IsActive
        };
        _db.PaidTypes.Add(entity);
        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task<PaidTypeDto> UpdateAsync(PaidTypeUpdateDto dto)
    {
        var entity = await _db.PaidTypes.FindAsync(dto.Id)
            ?? throw new InvalidOperationException("روش پرداخت یافت نشد");

        entity.PaidTypeName = dto.PaidTypeName.Trim();
        entity.CompanyId = dto.CompanyId;
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return Map(entity);
    }

    private static PaidTypeDto Map(PaidType entity) => new()
    {
        Id = entity.Id,
        PaidTypeName = entity.PaidTypeName,
        CompanyId = entity.CompanyId,
        IsActive = entity.IsActive
    };
}
