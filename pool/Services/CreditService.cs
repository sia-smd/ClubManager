using System.Globalization;
using Microsoft.EntityFrameworkCore;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class CreditService
{
    private readonly PoolManagerContext _db;
    private readonly CompanyServiceService _companyServiceService;
    private readonly PaidTypeService _paidTypeService;
    private readonly BankService _bankService;
    private readonly DiscountSiteService _discountSiteService;
    private readonly TypeServiceService _typeServiceService;

    public CreditService(
        PoolManagerContext db,
        CompanyServiceService companyServiceService,
        PaidTypeService paidTypeService,
        BankService bankService,
        DiscountSiteService discountSiteService,
        TypeServiceService typeServiceService)
    {
        _db = db;
        _companyServiceService = companyServiceService;
        _paidTypeService = paidTypeService;
        _bankService = bankService;
        _discountSiteService = discountSiteService;
        _typeServiceService = typeServiceService;
    }

    public async Task<CreditFormOptionsDto> GetFormOptionsAsync(int companyId)
    {
        var typeServices = await _typeServiceService.GetListAsync(activeOnly: true);
        var paidTypes = await _paidTypeService.GetListAsync(companyId, activeOnly: true);
        var companyServices = await _companyServiceService.GetActiveOptionsAsync(companyId);
        var banks = await _bankService.GetListAsync(companyId, activeOnly: true);
        var discountSites = await _discountSiteService.GetListAsync(companyId, activeOnly: true);

        return new CreditFormOptionsDto
        {
            TypeServices = typeServices.Select(x => new LookupItemDto
            {
                Id = x.Id,
                Name = x.TypeServiceName ?? $"نوع {x.Id}"
            }).ToList(),
            PaidTypes = paidTypes.Select(x => new LookupItemDto
            {
                Id = x.Id,
                Name = x.PaidTypeName
            }).ToList(),
            CompanyServices = companyServices,
            Banks = banks.Select(x => new LookupItemDto
            {
                Id = x.Id,
                Name = x.BankName
            }).ToList(),
            DiscountSites = discountSites.Select(x => new LookupItemDto
            {
                Id = x.Id,
                Name = x.SiteName ?? $"سایت {x.Id}"
            }).ToList()
        };
    }

    public async Task<IncomeReportResultDto> GetMyTodayAsync(int companyId, int userId)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var detailRows = await _db.Credits
            .AsNoTracking()
            .Include(c => c.CompanyService)
            .Include(c => c.Type)
            .Include(c => c.Bank)
            .Include(c => c.DiscountSite)
            .Include(c => c.PaidType)
            .Where(c =>
                c.ByUserId == userId &&
                c.PaidDate == today &&
                c.CompanyService != null &&
                c.CompanyService.CompanyId == companyId)
            .OrderByDescending(c => c.CreateDate)
            .ThenByDescending(c => c.Id)
            .Select(c => new IncomeDetailRowDto
            {
                Id = c.Id,
                PaidDate = c.PaidDate.HasValue ? c.PaidDate.Value.ToString("yyyy-MM-dd") : null,
                ServiceName = c.CompanyService!.ServiceName,
                TypeServiceName = c.Type != null ? c.Type.TypeServiceName : null,
                BankName = c.Bank != null ? c.Bank.BankName : null,
                SiteName = c.DiscountSite != null ? c.DiscountSite.SiteName : null,
                PaidTypeName = c.PaidType != null ? c.PaidType.PaidTypeName : null,
                TransactionNumber = c.TransactionNumber,
                FinalPrice = c.FinalPrice ?? 0,
                Discount = c.Discount ?? 0,
                PriceAmount = c.PriceAmount ?? 0
            })
            .ToListAsync();

        return new IncomeReportResultDto
        {
            DetailRows = detailRows,
            GrandTotalFinalPrice = detailRows.Sum(x => x.FinalPrice),
            GrandTotalDiscount = detailRows.Sum(x => x.Discount),
            GrandTotalPriceAmount = detailRows.Sum(x => x.PriceAmount),
            TotalCount = detailRows.Count
        };
    }

    public async Task<List<long>> CreateAsync(CreditCreateDto dto, int companyId, int byUserId)
    {
        if (dto.Quantity <= 0)
            throw new InvalidOperationException("تعداد باید بزرگ‌تر از صفر باشد");

        var service = await _db.CompanyServices
            .FirstOrDefaultAsync(x => x.Id == dto.CompanyServiceId && x.CompanyId == companyId && x.IsActive == true)
            ?? throw new InvalidOperationException("پکیج انتخاب‌شده معتبر نیست");

        var originalUnit = (long)service.Price;
        var saleUnit = dto.SalePricePerUnit > 0 ? dto.SalePricePerUnit : originalUnit;
        var discountPerRecord = originalUnit - saleUnit;
        if (discountPerRecord < 0) discountPerRecord = 0;

        var paidDate = ParsePaidDate(dto.PaidDate);
        var createdIds = new List<long>();

        for (var i = 0; i < dto.Quantity; i++)
        {
            var credit = new Credit
            {
                ByUserId = byUserId,
                PriceAmount = originalUnit,
                Discount = discountPerRecord,
                FinalPrice = saleUnit,
                BankId = dto.BankId,
                TransactionNumber = dto.TransactionNumber?.Trim(),
                PaidTypeId = dto.PaidTypeId,
                CompanyServiceId = dto.CompanyServiceId,
                PaidDate = paidDate,
                HaveDetail = false,
                CreateDate = DateTime.Now,
                TypeId = dto.TypeId,
                DiscountSiteId = dto.DiscountSiteId > 0 ? dto.DiscountSiteId : null
            };

            _db.Credits.Add(credit);
            await _db.SaveChangesAsync();
            createdIds.Add(credit.Id);
        }

        return createdIds;
    }

    private static DateOnly ParsePaidDate(string paidDate)
    {
        if (string.IsNullOrWhiteSpace(paidDate))
            return DateOnly.FromDateTime(DateTime.Today);

        var value = paidDate.Trim().Replace("/", "-");
        if (DateOnly.TryParse(value, CultureInfo.InvariantCulture, out var gregorian))
            return gregorian;

        var parts = paidDate.Split(['/', '-'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 3
            && int.TryParse(parts[0], out var y)
            && int.TryParse(parts[1], out var m)
            && int.TryParse(parts[2], out var d))
        {
            if (y < 1500)
            {
                var jalali = new System.Globalization.PersianCalendar();
                var dt = jalali.ToDateTime(y, m, d, 0, 0, 0, 0);
                return DateOnly.FromDateTime(dt);
            }
            return new DateOnly(y, m, d);
        }

        return DateOnly.FromDateTime(DateTime.Today);
    }
}
