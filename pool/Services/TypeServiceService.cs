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

    public async Task<TypeServiceDto> CreateAsync(TypeServiceCreateDto dto)
    {
        var entity = new TypeService
        {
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

    private static TypeServiceDto Map(TypeService entity) => new()
    {
        Id = entity.Id,
        TypeServiceName = entity.TypeServiceName
    };
}
