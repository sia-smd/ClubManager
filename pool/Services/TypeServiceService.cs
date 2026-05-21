using Microsoft.EntityFrameworkCore;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class TypeServiceService
{
    private readonly PoolManagerContext _db;

    public TypeServiceService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<List<TypeServiceDto>> GetListAsync(bool activeOnly)
    {
        _ = activeOnly;
        return await _db.TypeServices
            .OrderBy(x => x.Id)
            .Select(x => new TypeServiceDto
            {
                Id = x.Id,
                TypeServiceName = x.TypeServiceName
            })
            .ToListAsync();
    }

    public async Task<TypeServiceDto?> GetByIdAsync(int id) =>
        await _db.TypeServices
            .Where(x => x.Id == id)
            .Select(x => new TypeServiceDto
            {
                Id = x.Id,
                TypeServiceName = x.TypeServiceName
            })
            .FirstOrDefaultAsync();

    public async Task<TypeServiceDto> CreateAsync(TypeServiceCreateDto dto)
    {
        if (dto.Id <= 0)
            throw new InvalidOperationException("شناسه مدل پکیج الزامی است");

        if (await _db.TypeServices.AnyAsync(x => x.Id == dto.Id))
            throw new InvalidOperationException("این شناسه قبلاً ثبت شده است");

        var entity = new TypeService
        {
            Id = dto.Id,
            TypeServiceName = dto.TypeServiceName.Trim()
        };
        _db.TypeServices.Add(entity);
        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task<TypeServiceDto> UpdateAsync(TypeServiceUpdateDto dto)
    {
        var entity = await _db.TypeServices.FindAsync(dto.Id)
            ?? throw new InvalidOperationException("مدل پکیج یافت نشد");

        entity.TypeServiceName = dto.TypeServiceName.Trim();
        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task<int> GetNextIdAsync()
    {
        var maxId = await _db.TypeServices.MaxAsync(x => (int?)x.Id) ?? 0;
        return maxId + 1;
    }

    private static TypeServiceDto Map(TypeService entity) => new()
    {
        Id = entity.Id,
        TypeServiceName = entity.TypeServiceName
    };
}
