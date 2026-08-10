using Microsoft.EntityFrameworkCore;
using pool.Models;

namespace pool.Services;

public static class SubscriptionCatalogSeeder
{
    public static async Task SeedIfEmptyAsync(PoolManagerContext db, ILogger? logger = null)
    {
        if (!await db.SubscriptionBasePricings.AnyAsync())
        {
            db.SubscriptionBasePricings.Add(new SubscriptionBasePricing
            {
                Id = 1,
                MembershipUnitPrice = 1_000_000,
                MembershipUnitCredit = 1_000_000,
                SmsUnitPrice = 25_000,
                ChatUnitPricePerDay = 333_333,
                BotUnitPrice = 10_000_000
            });
            await db.SaveChangesAsync();
        }

        // برای دیتابیس‌های موجود که کاتالوگ دارند، فقط آیتم ربات را اضافه کن
        await EnsureBotCatalogItemAsync(db, logger);

        if (await db.SubscriptionCatalogItems.AnyAsync())
            return;

        logger?.LogInformation("Seeding default subscription catalog...");

        var daily30 = new SubscriptionCatalogItem
        {
            Name = "عضویت ۳۰ روزه",
            Description = "اعتبار ۳۰ میلیون تومانی — معادل ۳۰ روز (۱ میلیون روزانه)",
            ItemType = SubscriptionItemType.Daily,
            Quantity = 30,
            OriginalPrice = 30_000_000,
            Price = 30_000_000,
            MembershipCredit = 30_000_000,
            SortOrder = 1,
            IsActive = true
        };

        var daily60 = new SubscriptionCatalogItem
        {
            Name = "عضویت ۶۰ روزه (تخفیف)",
            Description = "اعتبار ۶۰ میلیون تومانی با قیمت ۴۰ میلیون — ۲۰ میلیون تخفیف خرید یکجا",
            ItemType = SubscriptionItemType.Daily,
            Quantity = 60,
            OriginalPrice = 60_000_000,
            Price = 40_000_000,
            DiscountType = SubscriptionDiscountType.FixedAmount,
            DiscountValue = 20_000_000,
            MembershipCredit = 60_000_000,
            SortOrder = 2,
            IsActive = true
        };

        var sms200 = new SubscriptionCatalogItem
        {
            Name = "بسته ۲۰۰ پیامک",
            Description = "۲۰۰ پیامک برای اطلاع‌رسانی به مشتریان و پرسنل",
            ItemType = SubscriptionItemType.Sms,
            Quantity = 200,
            OriginalPrice = 5_000_000,
            Price = 5_000_000,
            SmsQuantity = 200,
            SortOrder = 3,
            IsActive = true
        };

        var chat = new SubscriptionCatalogItem
        {
            Name = "اشتراک چت باشگاه",
            Description = "فعال‌سازی پیام‌رسان داخلی و گروه‌های باشگاه",
            ItemType = SubscriptionItemType.Chat,
            Quantity = 30,
            OriginalPrice = 10_000_000,
            Price = 10_000_000,
            EnablesChat = true,
            SortOrder = 4,
            IsActive = true
        };

        var bot = new SubscriptionCatalogItem
        {
            Name = "اشتراک ربات بله / تلگرام",
            Description = "فعال‌سازی ربات اطلاع‌رسانی و مانیتور ربات برای باشگاه",
            ItemType = SubscriptionItemType.Bot,
            Quantity = 1,
            OriginalPrice = 10_000_000,
            Price = 10_000_000,
            EnablesBot = true,
            SortOrder = 5,
            IsActive = true
        };

        db.SubscriptionCatalogItems.AddRange(daily30, daily60, sms200, chat, bot);
        await db.SaveChangesAsync();

        var bronze = new SubscriptionPackage
        {
            Name = "برنز",
            Description = "عضویت ۳۰ روزه + ۲۰۰ پیامک",
            Price = 32_000_000,
            SortOrder = 1,
            IsActive = true,
            Items =
            [
                new SubscriptionPackageItem { CatalogItemId = daily30.Id, Quantity = 1 },
                new SubscriptionPackageItem { CatalogItemId = sms200.Id, Quantity = 1 }
            ]
        };

        var platinum = new SubscriptionPackage
        {
            Name = "پلاتینیوم",
            Description = "عضویت ۶۰ روزه + ۲۰۰ پیامک + چت",
            Price = 45_000_000,
            SortOrder = 2,
            IsActive = true,
            Items =
            [
                new SubscriptionPackageItem { CatalogItemId = daily60.Id, Quantity = 1 },
                new SubscriptionPackageItem { CatalogItemId = sms200.Id, Quantity = 1 },
                new SubscriptionPackageItem { CatalogItemId = chat.Id, Quantity = 1 }
            ]
        };

        db.SubscriptionPackages.AddRange(bronze, platinum);
        await db.SaveChangesAsync();

        logger?.LogInformation("Subscription catalog seeded: 5 items, 2 packages.");
    }

    private static async Task EnsureBotCatalogItemAsync(PoolManagerContext db, ILogger? logger)
    {
        // پاکسازی آیتم‌های اشتباه انگلیسی که قبلاً به‌اشتباه seed شده بودند
        var junk = await db.SubscriptionCatalogItems
            .Where(i => i.Name == "Robot" || i.Name == "Membership")
            .ToListAsync();
        if (junk.Count > 0)
        {
            foreach (var item in junk)
                item.IsActive = false;
            await db.SaveChangesAsync();
            logger?.LogWarning("Deactivated {Count} junk subscription catalog item(s): Robot/Membership", junk.Count);
        }

        var botItems = await db.SubscriptionCatalogItems
            .Where(i => i.ItemType == SubscriptionItemType.Bot)
            .ToListAsync();

        var good = botItems.FirstOrDefault(i =>
            i.Name != "Robot" && i.Name != "Membership");

        if (good is null)
        {
            db.SubscriptionCatalogItems.Add(new SubscriptionCatalogItem
            {
                Name = "اشتراک ربات بله / تلگرام",
                Description = "فعال‌سازی ربات اطلاع‌رسانی و مانیتور ربات برای باشگاه",
                ItemType = SubscriptionItemType.Bot,
                Quantity = 1,
                OriginalPrice = 10_000_000,
                Price = 10_000_000,
                EnablesBot = true,
                SortOrder = 50,
                IsActive = true
            });
            await db.SaveChangesAsync();
            logger?.LogInformation("Seeded Bot subscription catalog item.");
            return;
        }

        var dirty = false;
        if (!good.EnablesBot)
        {
            good.EnablesBot = true;
            dirty = true;
        }
        if (!good.IsActive)
        {
            good.IsActive = true;
            dirty = true;
        }
        if (dirty)
        {
            await db.SaveChangesAsync();
            logger?.LogInformation("Repaired Bot subscription catalog item {Id}.", good.Id);
        }
    }
}
