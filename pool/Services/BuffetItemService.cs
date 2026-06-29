using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class BuffetItemService
{
    private readonly PoolManagerContext _db;

    public BuffetItemService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<List<BuffetItemDto>> GetListAsync(int companyId, bool activeOnly)
    {
        var query = _db.BuffetItems.Where(x => x.CompanyId == companyId);
        if (activeOnly)
            query = query.Where(x => x.IsActive == true);

        return await query
            .OrderBy(x => x.ItemName)
            .Select(x => new BuffetItemDto
            {
                Id = x.Id,
                CompanyId = x.CompanyId,
                ItemName = x.ItemName,
                Category = x.Category,
                Quantity = x.Quantity,
                Unit = x.Unit,
                PurchasePrice = x.PurchasePrice,
                SellingPrice = x.SellingPrice,
                MinStockQuantity = x.MinStockQuantity,
                ExpiryDate = x.ExpiryDate,
                IsActive = x.IsActive ?? true
            })
            .ToListAsync();
    }

    public async Task<BuffetItemDto> CreateAsync(BuffetItemCreateDto dto, int companyId)
    {
        var entity = new BuffetItem
        {
            CompanyId = companyId,
            ItemName = dto.ItemName.Trim(),
            Category = string.IsNullOrWhiteSpace(dto.Category) ? null : dto.Category.Trim(),
            Quantity = dto.Quantity,
            Unit = string.IsNullOrWhiteSpace(dto.Unit) ? null : dto.Unit.Trim(),
            PurchasePrice = dto.PurchasePrice,
            SellingPrice = dto.SellingPrice,
            MinStockQuantity = dto.MinStockQuantity,
            ExpiryDate = DateParseHelper.TryParseToDateOnly(dto.ExpiryDate),
            IsActive = dto.IsActive,
            CreateDate = DateTime.Now
        };

        _db.BuffetItems.Add(entity);
        await _db.SaveChangesAsync();
        return Map(entity);
    }

    public async Task<BuffetItemDto> UpdateAsync(BuffetItemUpdateDto dto, int companyId)
    {
        var entity = await _db.BuffetItems
            .FirstOrDefaultAsync(x => x.Id == dto.Id && x.CompanyId == companyId)
            ?? throw new InvalidOperationException("ماده بوفه یافت نشد");

        entity.ItemName = dto.ItemName.Trim();
        entity.Category = string.IsNullOrWhiteSpace(dto.Category) ? null : dto.Category.Trim();
        entity.Quantity = dto.Quantity;
        entity.Unit = string.IsNullOrWhiteSpace(dto.Unit) ? null : dto.Unit.Trim();
        entity.PurchasePrice = dto.PurchasePrice;
        entity.SellingPrice = dto.SellingPrice;
        entity.MinStockQuantity = dto.MinStockQuantity;
        entity.ExpiryDate = DateParseHelper.TryParseToDateOnly(dto.ExpiryDate);
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();
        return Map(entity);
    }

    private static BuffetItemDto Map(BuffetItem entity) => new()
    {
        Id = entity.Id,
        CompanyId = entity.CompanyId,
        ItemName = entity.ItemName,
        Category = entity.Category,
        Quantity = entity.Quantity,
        Unit = entity.Unit,
        PurchasePrice = entity.PurchasePrice,
        SellingPrice = entity.SellingPrice,
        MinStockQuantity = entity.MinStockQuantity,
        ExpiryDate = entity.ExpiryDate,
        IsActive = entity.IsActive ?? true
    };
}
