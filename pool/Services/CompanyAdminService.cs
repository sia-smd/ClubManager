using Microsoft.EntityFrameworkCore;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class CompanyAdminService
{
    private readonly PoolManagerContext _db;
    private readonly ChatIntegrationService _chat;

    public CompanyAdminService(PoolManagerContext db, ChatIntegrationService chat)
    {
        _db = db;
        _chat = chat;
    }

    public async Task<List<CompanyListItemDto>> GetListAsync(bool activeOnly = false)
    {
        var query = _db.Companies.AsNoTracking();
        if (activeOnly)
            query = query.Where(c => c.IsActive != false);

        return await query
            .OrderByDescending(c => c.Id)
            .Select(c => new CompanyListItemDto
            {
                Id = c.Id,
                CompanyName = c.CompanyName ?? $"باشگاه #{c.Id}",
                Phone = c.Phone,
                Address = c.Address,
                Description = c.Description,
                IsActive = c.IsActive ?? false,
                ChatChannelId = c.ChatChannelId,
                CreateDate = c.CreateDate
            })
            .ToListAsync();
    }

    public async Task<CompanyListItemDto> CreateAsync(CompanyCreateDto dto, int createdByUserId)
    {
        var name = dto.CompanyName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("نام باشگاه الزامی است");

        if (await _db.Companies.AnyAsync(c => c.CompanyName == name && c.IsActive != false))
            throw new InvalidOperationException("باشگاهی با این نام قبلاً ثبت شده است");

        var entity = new Company
        {
            CompanyName = name,
            Description = dto.Description?.Trim(),
            Phone = dto.Phone?.Trim(),
            Address = dto.Address?.Trim(),
            IsActive = dto.IsActive,
            CreateDate = DateTime.Now,
            MemberShip = 0
        };

        _db.Companies.Add(entity);
        await _db.SaveChangesAsync();

        _db.Units.Add(new Unit
        {
            UnitName = "واحد اصلی",
            CompanyId = entity.Id,
            IsActive = true
        });
        await _db.SaveChangesAsync();

        await _chat.OnCompanyCreatedAsync(entity.Id, createdByUserId);

        return Map(entity);
    }

    public async Task<CompanyListItemDto> UpdateAsync(CompanyUpdateDto dto)
    {
        if (dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.CompanyName))
            throw new InvalidOperationException("اطلاعات نامعتبر است");

        var entity = await _db.Companies.FirstOrDefaultAsync(c => c.Id == dto.Id)
            ?? throw new InvalidOperationException("باشگاه یافت نشد");

        entity.CompanyName = dto.CompanyName.Trim();
        entity.Description = dto.Description?.Trim();
        entity.Phone = dto.Phone?.Trim();
        entity.Address = dto.Address?.Trim();
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task DeleteAsync(int id)
    {
        if (id <= 0)
            throw new InvalidOperationException("شناسه نامعتبر است");

        var entity = await _db.Companies.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new InvalidOperationException("باشگاه یافت نشد");

        if (entity.IsActive == false)
            throw new InvalidOperationException("این باشگاه قبلاً غیرفعال شده است");

        entity.IsActive = false;
        await _db.SaveChangesAsync();
    }

    private static CompanyListItemDto Map(Company entity) => new()
    {
        Id = entity.Id,
        CompanyName = entity.CompanyName ?? $"باشگاه #{entity.Id}",
        Phone = entity.Phone,
        Address = entity.Address,
        Description = entity.Description,
        IsActive = entity.IsActive ?? false,
        ChatChannelId = entity.ChatChannelId,
        CreateDate = entity.CreateDate
    };
}
