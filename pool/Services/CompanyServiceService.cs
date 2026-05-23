using Microsoft.EntityFrameworkCore;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class CompanyServiceService
{
    private readonly PoolManagerContext _db;

    public CompanyServiceService(PoolManagerContext db)
    {
        _db = db;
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

    public async Task<CompanyServiceDto> CreateAsync(CompanyServiceCreateDto dto, int companyId)
    {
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
        return Map(entity);
    }

    public async Task<CompanyServiceDto> UpdateAsync(CompanyServiceUpdateDto dto, int companyId)
    {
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
        return Map(entity);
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
