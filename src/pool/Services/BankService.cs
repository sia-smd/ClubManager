using Microsoft.EntityFrameworkCore;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class BankService
{
    private readonly PoolManagerContext _db;

    public BankService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<List<BankDto>> GetListAsync(int companyId, bool activeOnly)
    {
        var query = _db.Banks.Where(x => x.CompanyId == companyId);
        if (activeOnly)
            query = query.Where(x => x.IsActive == true);

        return await query
            .OrderBy(x => x.Id)
            .Select(x => new BankDto
            {
                Id = x.Id,
                BankName = x.BankName,
                CompanyId = x.CompanyId,
                ApiKey = x.ApiKey,
                SecurityCode = x.SecurityCode,
                Username = x.Username,
                IsActive = x.IsActive ?? false
            })
            .ToListAsync();
    }

    public async Task<BankDto> CreateAsync(BankCreateDto dto, int companyId)
    {
        var entity = new Bank
        {
            BankName = dto.BankName.Trim(),
            CompanyId = companyId,
            ApiKey = dto.ApiKey,
            SecurityCode = dto.SecurityCode,
            Username = dto.Username,
            IsActive = dto.IsActive
        };
        _db.Banks.Add(entity);
        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task<BankDto> UpdateAsync(BankUpdateDto dto, int companyId)
    {
        var entity = await _db.Banks
            .FirstOrDefaultAsync(x => x.Id == dto.Id && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("بانک یافت نشد");

        entity.BankName = dto.BankName.Trim();
        entity.ApiKey = dto.ApiKey;
        entity.SecurityCode = dto.SecurityCode;
        entity.Username = dto.Username;
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task DeleteAsync(int id, int companyId)
    {
        var entity = await _db.Banks
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("بانک یافت نشد");

        entity.IsActive = false;
        await _db.SaveChangesAsync();
    }

    private static BankDto Map(Bank entity) => new()
    {
        Id = entity.Id,
        BankName = entity.BankName,
        CompanyId = entity.CompanyId,
        ApiKey = entity.ApiKey,
        SecurityCode = entity.SecurityCode,
        Username = entity.Username,
        IsActive = entity.IsActive ?? false
    };
}
