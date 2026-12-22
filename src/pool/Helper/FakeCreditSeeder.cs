using Microsoft.EntityFrameworkCore;
using pool.Models;

namespace pool.Helper;

public static class FakeCreditSeeder
{
    public static async Task<int> SeedAsync(PoolManagerContext db, int companyId = 1, int monthsBack = 2)
    {
        var services = await db.CompanyServices
            .Where(x => x.CompanyId == companyId && x.IsActive == true)
            .Select(x => new { x.Id, x.Price })
            .ToListAsync();

        if (services.Count == 0)
            throw new InvalidOperationException($"هیچ پکیج فعالی برای شرکت {companyId} یافت نشد");

        var bankIds = await db.Banks
            .Where(x => x.CompanyId == companyId && x.IsActive == true)
            .Select(x => x.Id)
            .ToListAsync();

        var paidTypeIds = await db.PaidTypes
            .Where(x => x.CompanyId == companyId && x.IsActive == true)
            .Select(x => x.Id)
            .ToListAsync();

        var typeIds = await db.TypeServices.Select(x => x.Id).ToListAsync();

        var discountSiteIds = await db.DiscountSites
            .Where(x => x.CompanyId == companyId && x.IsActive == true)
            .Select(x => x.Id)
            .ToListAsync();

        var userIds = await db.UserCompanies
            .Where(x => x.CompanyId == companyId && x.IsActive)
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync();

        if (bankIds.Count == 0 || paidTypeIds.Count == 0 || typeIds.Count == 0 || userIds.Count == 0)
            throw new InvalidOperationException("داده مرجع (بانک، روش پرداخت، نوع سرویس یا کاربر) برای seed کافی نیست");

        var today = DateOnly.FromDateTime(DateTime.Today);
        var startDate = today.AddMonths(-monthsBack);
        var credits = new List<Credit>();
        var rng = Random.Shared;
        var txCounter = (int)(DateTime.UtcNow.Ticks % 1_000_000);

        for (var day = startDate; day < today; day = day.AddDays(1))
        {
            var dailyCount = rng.Next(10, 21);

            for (var i = 0; i < dailyCount; i++)
            {
                var service = services[rng.Next(services.Count)];
                var original = (long)service.Price;
                var discountPercent = rng.Next(0, 21);
                var saleUnit = original - (original * discountPercent / 100);
                if (saleUnit < 0) saleUnit = 0;

                var paidDateTime = day.ToDateTime(new TimeOnly(
                    rng.Next(8, 21),
                    rng.Next(0, 60),
                    0));

                int? discountSiteId = null;
                if (discountSiteIds.Count > 0 && rng.Next(100) < 25)
                    discountSiteId = discountSiteIds[rng.Next(discountSiteIds.Count)];

                txCounter++;
                credits.Add(new Credit
                {
                    ByUserId = userIds[rng.Next(userIds.Count)],
                    PriceAmount = original,
                    Discount = original - saleUnit,
                    FinalPrice = saleUnit,
                    BankId = bankIds[rng.Next(bankIds.Count)],
                    PaidTypeId = paidTypeIds[rng.Next(paidTypeIds.Count)],
                    CompanyServiceId = service.Id,
                    TypeId = typeIds[rng.Next(typeIds.Count)],
                    DiscountSiteId = discountSiteId,
                    TransactionNumber = $"TX{day:yyyyMMdd}{txCounter % 100000:D5}",
                    PaidDate = day,
                    HaveDetail = false,
                    CreateDate = paidDateTime
                });
            }
        }

        const int batchSize = 200;
        for (var i = 0; i < credits.Count; i += batchSize)
        {
            var batch = credits.Skip(i).Take(batchSize).ToList();
            db.Credits.AddRange(batch);
            await db.SaveChangesAsync();
        }

        return credits.Count;
    }
}
