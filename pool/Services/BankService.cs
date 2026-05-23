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

    public async Task<List<BankDto>> GetListAsync(bool activeOnly)
    {
        var query = _db.Banks.AsQueryable();
        if (activeOnly)
            query = query.Where(x => x.IsActive == true);

        return await query
            .OrderBy(x => x.Id)
            .Select(x => new BankDto
            {
                Id = x.Id,
                BankName = x.BankName,
                ApiKey = x.ApiKey,
                SecurityCode = x.SecurityCode,
                Username = x.Username,
                IsActive = x.IsActive ?? false
            })
            .ToListAsync();
    }

    public async Task<BankDto?> GetByIdAsync(int id)
    {
        return await _db.Banks
            .Where(x => x.Id == id)
            .Select(x => new BankDto
            {
                Id = x.Id,
                BankName = x.BankName,
                ApiKey = x.ApiKey,
                SecurityCode = x.SecurityCode,
                Username = x.Username,
                IsActive = x.IsActive ?? false
            })
            .FirstOrDefaultAsync();
    }

    public async Task<BankDto> CreateAsync(BankCreateDto dto)
    {
        var entity = new Bank
        {
            BankName = dto.BankName.Trim(),
            ApiKey = dto.ApiKey??"",
            SecurityCode = dto.SecurityCode ?? "",
            Username = dto.Username ?? "",
            IsActive = dto.IsActive
        };
        _db.Banks.Add(entity);
        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task<BankDto> UpdateAsync(BankUpdateDto dto)
    {
        var entity = await _db.Banks.FindAsync(dto.Id)
            ?? throw new InvalidOperationException("بانک یافت نشد");

        entity.BankName = dto.BankName.Trim();
        entity.ApiKey = dto.ApiKey;
        entity.SecurityCode = dto.SecurityCode;
        entity.Username = dto.Username;
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return Map(entity);
    }

    private static BankDto Map(Bank entity) => new()
    {
        Id = entity.Id,
        BankName = entity.BankName,
        ApiKey = entity.ApiKey,
        SecurityCode = entity.SecurityCode,
        Username = entity.Username,
        IsActive = entity.IsActive ?? false
    };
}
