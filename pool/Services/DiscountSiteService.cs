using Microsoft.EntityFrameworkCore;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class DiscountSiteService
{
    private readonly PoolManagerContext _db;

    public DiscountSiteService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<List<DiscountSiteDto>> GetListAsync(bool activeOnly)
    {
        var query = _db.DiscountSites.AsQueryable();
        if (activeOnly)
            query = query.Where(x => x.IsActive == true);

        return await query
            .OrderBy(x => x.Id)
            .Select(x => new DiscountSiteDto
            {
                Id = x.Id,
                SiteName = x.SiteName,
                DiscountPercent = x.DiscountPercent,
                StartDate = x.StartDate,
                EndDate = x.EndDate,
                IsActive = x.IsActive ?? false
            })
            .ToListAsync();
    }

    public async Task<DiscountSiteDto?> GetByIdAsync(int id) =>
        await _db.DiscountSites
            .Where(x => x.Id == id)
            .Select(x => new DiscountSiteDto
            {
                Id = x.Id,
                SiteName = x.SiteName,
                DiscountPercent = x.DiscountPercent,
                StartDate = x.StartDate,
                EndDate = x.EndDate,
                IsActive = x.IsActive ?? false
            })
            .FirstOrDefaultAsync();

    public async Task<DiscountSiteDto> CreateAsync(DiscountSiteCreateDto dto)
    {
        var entity = new DiscountSite
        {
            SiteName = dto.SiteName.Trim(),
            DiscountPercent = dto.DiscountPercent,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            IsActive = dto.IsActive
        };
        _db.DiscountSites.Add(entity);
        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task<DiscountSiteDto> UpdateAsync(DiscountSiteUpdateDto dto)
    {
        var entity = await _db.DiscountSites.FindAsync(dto.Id)
            ?? throw new InvalidOperationException("سایت تخفیفی یافت نشد");

        entity.SiteName = dto.SiteName.Trim();
        entity.DiscountPercent = dto.DiscountPercent;
        entity.StartDate = dto.StartDate;
        entity.EndDate = dto.EndDate;
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return Map(entity);
    }

    private static DiscountSiteDto Map(DiscountSite entity) => new()
    {
        Id = entity.Id,
        SiteName = entity.SiteName,
        DiscountPercent = entity.DiscountPercent,
        StartDate = entity.StartDate,
        EndDate = entity.EndDate,
        IsActive = entity.IsActive ?? false
    };
}
