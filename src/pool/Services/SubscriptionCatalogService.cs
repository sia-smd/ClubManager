using Microsoft.EntityFrameworkCore;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class SubscriptionCatalogService
{
    private readonly PoolManagerContext _db;

    public SubscriptionCatalogService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<SubscriptionBasePricing> EnsureBasePricingAsync()
    {
        var pricing = await _db.SubscriptionBasePricings.FindAsync(1);
        if (pricing is not null)
            return pricing;

        pricing = new SubscriptionBasePricing
        {
            Id = 1,
            MembershipUnitPrice = 1_000_000,
            MembershipUnitCredit = 1_000_000,
            SmsUnitPrice = 25_000,
            ChatUnitPricePerDay = 333_333,
            BotUnitPrice = 10_000_000
        };
        _db.SubscriptionBasePricings.Add(pricing);
        await _db.SaveChangesAsync();
        return pricing;
    }

    public async Task<SubscriptionBasePricingDto> GetBasePricingAsync()
    {
        var pricing = await EnsureBasePricingAsync();
        return MapBasePricing(pricing);
    }

    public async Task<SubscriptionBasePricingDto> SaveBasePricingAsync(SubscriptionBasePricingSaveDto dto)
    {
        var pricing = await EnsureBasePricingAsync();
        pricing.MembershipUnitPrice = Math.Max(0, dto.MembershipUnitPrice);
        pricing.MembershipUnitCredit = Math.Max(0, dto.MembershipUnitCredit);
        pricing.SmsUnitPrice = Math.Max(0, dto.SmsUnitPrice);
        pricing.ChatUnitPricePerDay = Math.Max(0, dto.ChatUnitPricePerDay);
        pricing.BotUnitPrice = Math.Max(0, dto.BotUnitPrice);
        pricing.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return MapBasePricing(pricing);
    }

    public async Task<List<SubscriptionCatalogItemDto>> GetCatalogItemsAsync(bool activeOnly = false)
    {
        await EnsureBasePricingAsync();

        var query = _db.SubscriptionCatalogItems.AsNoTracking();
        if (activeOnly)
            query = query.Where(i => i.IsActive);

        var items = await query
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Name)
            .ToListAsync();

        return items.Select(MapCatalogItem).ToList();
    }

    public async Task<SubscriptionCatalogItemDto> SaveCatalogItemAsync(SubscriptionCatalogItemSaveDto dto)
    {
        var basePricing = await EnsureBasePricingAsync();

        SubscriptionCatalogItem entity;
        if (dto.Id > 0)
        {
            entity = await _db.SubscriptionCatalogItems.FirstAsync(i => i.Id == dto.Id);
        }
        else
        {
            entity = new SubscriptionCatalogItem();
            _db.SubscriptionCatalogItems.Add(entity);
        }

        entity.Name = dto.Name.Trim();
        entity.Description = dto.Description?.Trim();
        entity.ItemType = dto.ItemType;
        entity.Quantity = Math.Max(1, dto.Quantity);
        entity.DiscountType = dto.DiscountType;
        entity.DiscountValue = Math.Max(0, dto.DiscountValue);
        entity.IsActive = dto.IsActive;
        entity.SortOrder = dto.SortOrder;

        entity.OriginalPrice = SubscriptionPricingHelper.CalcCatalogOriginal(entity.ItemType, entity.Quantity, basePricing);
        entity.Price = SubscriptionPricingHelper.ApplyDiscount(entity.OriginalPrice, entity.DiscountType, entity.DiscountValue);
        SubscriptionPricingHelper.ApplyCatalogBenefits(entity, basePricing);

        await _db.SaveChangesAsync();
        return MapCatalogItem(entity);
    }

    public async Task DeleteCatalogItemAsync(int id)
    {
        var entity = await _db.SubscriptionCatalogItems.FirstOrDefaultAsync(i => i.Id == id)
            ?? throw new InvalidOperationException("آیتم یافت نشد");
        entity.IsActive = false;
        await _db.SaveChangesAsync();
    }

    public async Task SetCatalogItemActiveAsync(int id, bool isActive)
    {
        var entity = await _db.SubscriptionCatalogItems.FirstOrDefaultAsync(i => i.Id == id)
            ?? throw new InvalidOperationException("آیتم یافت نشد");
        entity.IsActive = isActive;
        await _db.SaveChangesAsync();
    }

    public async Task SetPackageActiveAsync(int id, bool isActive)
    {
        var entity = await _db.SubscriptionPackages.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new InvalidOperationException("بسته یافت نشد");
        entity.IsActive = isActive;
        await _db.SaveChangesAsync();
    }

    public async Task<List<SubscriptionPackageDto>> GetPackagesAsync(bool activeOnly = false)
    {
        var query = _db.SubscriptionPackages.AsNoTracking()
            .Include(p => p.Items)
            .ThenInclude(i => i.CatalogItem)
            .AsQueryable();

        if (activeOnly)
            query = query.Where(p => p.IsActive);

        var packages = await query
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Name)
            .ToListAsync();

        return packages.Select(MapPackage).ToList();
    }

    public async Task<SubscriptionPackageDto> SavePackageAsync(SubscriptionPackageSaveDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new InvalidOperationException("نام بسته الزامی است");

        if (dto.Items.Count == 0)
            throw new InvalidOperationException("حداقل یک آیتم به بسته اضافه کنید");

        var basePricing = await EnsureBasePricingAsync();

        SubscriptionPackage entity;
        if (dto.Id > 0)
        {
            entity = await _db.SubscriptionPackages
                .Include(p => p.Items)
                .FirstAsync(p => p.Id == dto.Id);
            _db.SubscriptionPackageItems.RemoveRange(entity.Items);
        }
        else
        {
            entity = new SubscriptionPackage();
            _db.SubscriptionPackages.Add(entity);
        }

        entity.Name = dto.Name.Trim();
        entity.Description = dto.Description?.Trim();
        entity.IsActive = dto.IsActive;
        entity.SortOrder = dto.SortOrder;
        entity.Price = 0;

        foreach (var line in dto.Items)
        {
            var itemType = line.ItemType;
            if (itemType == 0 && line.CatalogItemId > 0)
            {
                var catalogItem = await _db.SubscriptionCatalogItems.AsNoTracking()
                    .FirstOrDefaultAsync(i => i.Id == line.CatalogItemId)
                    ?? throw new InvalidOperationException("آیتم کاتالوگ یافت نشد");
                itemType = catalogItem.ItemType;
            }

            if (itemType == 0)
                throw new InvalidOperationException("نوع سرویس پایه را انتخاب کنید");

            var qty = Math.Max(1, line.Quantity);
            var original = SubscriptionPricingHelper.CalcLineOriginal(itemType, qty, basePricing);
            var final = SubscriptionPricingHelper.ApplyDiscount(original, line.DiscountType, line.DiscountValue);

            entity.Items.Add(new SubscriptionPackageItem
            {
                CatalogItemId = line.CatalogItemId > 0 ? line.CatalogItemId : null,
                ItemType = itemType,
                Quantity = qty,
                DiscountType = line.DiscountType,
                DiscountValue = Math.Max(0, line.DiscountValue),
                OriginalPrice = original,
                FinalPrice = final
            });

            entity.Price += final;
        }

        await _db.SaveChangesAsync();
        return MapPackage(await _db.SubscriptionPackages.AsNoTracking()
            .Include(p => p.Items)
            .ThenInclude(i => i.CatalogItem)
            .FirstAsync(p => p.Id == entity.Id));
    }

    public async Task DeletePackageAsync(int id)
    {
        var entity = await _db.SubscriptionPackages.FirstOrDefaultAsync(p => p.Id == id)
            ?? throw new InvalidOperationException("بسته یافت نشد");
        entity.IsActive = false;
        await _db.SaveChangesAsync();
    }

    private static SubscriptionBasePricingDto MapBasePricing(SubscriptionBasePricing pricing) => new()
    {
        MembershipUnitPrice = pricing.MembershipUnitPrice,
        MembershipUnitCredit = pricing.MembershipUnitCredit,
        SmsUnitPrice = pricing.SmsUnitPrice,
        ChatUnitPricePerDay = pricing.ChatUnitPricePerDay,
        BotUnitPrice = pricing.BotUnitPrice
    };

    private static SubscriptionCatalogItemDto MapCatalogItem(SubscriptionCatalogItem i) => new()
    {
        Id = i.Id,
        Name = i.Name,
        Description = i.Description,
        ItemType = i.ItemType,
        ItemTypeName = GetItemTypeName(i.ItemType),
        Quantity = i.Quantity > 0 ? i.Quantity : 1,
        QuantityLabel = SubscriptionPricingHelper.QuantityLabel(i.ItemType),
        DiscountType = i.DiscountType,
        DiscountTypeName = SubscriptionPricingHelper.DiscountTypeName(i.DiscountType),
        DiscountValue = i.DiscountValue,
        OriginalPrice = i.OriginalPrice > 0 ? i.OriginalPrice : i.Price,
        Price = i.Price,
        MembershipCredit = i.MembershipCredit,
        SmsQuantity = i.SmsQuantity,
        EnablesChat = i.EnablesChat,
        EnablesBot = i.EnablesBot,
        IsActive = i.IsActive,
        SortOrder = i.SortOrder
    };

    private static SubscriptionPackageDto MapPackage(SubscriptionPackage p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Description = p.Description,
        Price = p.Price,
        IsActive = p.IsActive,
        SortOrder = p.SortOrder,
        Items = p.Items.Select(i =>
        {
            var itemType = i.ItemType != 0 ? i.ItemType : i.CatalogItem?.ItemType ?? SubscriptionItemType.Daily;
            return new SubscriptionPackageItemDto
            {
                Id = i.Id,
                CatalogItemId = i.CatalogItemId ?? 0,
                CatalogItemName = i.CatalogItem?.Name ?? GetItemTypeName(itemType),
                ItemType = itemType,
                ItemTypeName = GetItemTypeName(itemType),
                Quantity = i.Quantity,
                QuantityLabel = SubscriptionPricingHelper.QuantityLabel(itemType),
                DiscountType = i.DiscountType,
                DiscountTypeName = SubscriptionPricingHelper.DiscountTypeName(i.DiscountType),
                DiscountValue = i.DiscountValue,
                OriginalPrice = i.OriginalPrice,
                FinalPrice = i.FinalPrice > 0 ? i.FinalPrice : i.OriginalPrice
            };
        }).ToList()
    };

    private static string GetItemTypeName(SubscriptionItemType type) => type switch
    {
        SubscriptionItemType.Daily => "عضویت",
        SubscriptionItemType.Sms => "پیامک",
        SubscriptionItemType.Chat => "چت",
        SubscriptionItemType.Bot => "ربات",
        _ => type.ToString()
    };
}
