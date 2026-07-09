using System.Globalization;
using Microsoft.EntityFrameworkCore;
using pool.Helper;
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
    private readonly MemberService _memberService;
    private readonly UserSessionService _userSessionService;
    private readonly ChatIntegrationService _chat;

    public CreditService(
        PoolManagerContext db,
        CompanyServiceService companyServiceService,
        PaidTypeService paidTypeService,
        BankService bankService,
        DiscountSiteService discountSiteService,
        TypeServiceService typeServiceService,
        MemberService memberService,
        UserSessionService userSessionService,
        ChatIntegrationService chat)
    {
        _db = db;
        _companyServiceService = companyServiceService;
        _paidTypeService = paidTypeService;
        _bankService = bankService;
        _discountSiteService = discountSiteService;
        _typeServiceService = typeServiceService;
        _memberService = memberService;
        _userSessionService = userSessionService;
        _chat = chat;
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
            .Where(c =>
                c.ByUserId == userId &&
                c.PaidDate == today &&
                (
                    (c.CompanyService != null && c.CompanyService.CompanyId == companyId) ||
                    (c.HaveDetail && c.CreditDetails.Any(d => d.BuffetItem.CompanyId == companyId))
                ))
            .OrderByDescending(c => c.CreateDate)
            .ThenByDescending(c => c.Id)
            .Select(c => new IncomeDetailRowDto
            {
                Id = c.Id,
                PaidDate = c.PaidDate.HasValue ? c.PaidDate.Value.ToString("yyyy-MM-dd") : null,
                ServiceName = c.HaveDetail
                    ? "بوفه"
                    : c.CompanyService!.ServiceName,
                TypeServiceName = c.Type != null ? c.Type.TypeServiceName : null,
                BankName = c.Bank != null ? c.Bank.BankName : null,
                SiteName = c.DiscountSite != null ? c.DiscountSite.SiteName : null,
                PaidTypeName = c.PaidType != null ? c.PaidType.PaidTypeName : null,
                TransactionNumber = c.TransactionNumber,
                FinalPrice = c.FinalPrice ?? 0,
                Discount = c.Discount ?? 0,
                PriceAmount = c.PriceAmount ?? 0,
                HaveDetail = c.HaveDetail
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

    public async Task<BuffetFormOptionsDto> GetBuffetFormOptionsAsync(int companyId)
    {
        var items = await _db.BuffetItems
            .Where(x => x.CompanyId == companyId && x.IsActive == true && x.Quantity > 0)
            .OrderBy(x => x.ItemName)
            .Select(x => new BuffetStaffItemDto
            {
                Id = x.Id,
                ItemName = x.ItemName,
                Unit = x.Unit,
                StockQuantity = x.Quantity,
                SellingPrice = x.SellingPrice
            })
            .ToListAsync();

        var paidTypes = await _paidTypeService.GetListAsync(companyId, activeOnly: true);

        return new BuffetFormOptionsDto
        {
            Items = items,
            PaidTypes = paidTypes.Select(x => new LookupItemDto
            {
                Id = x.Id,
                Name = x.PaidTypeName
            }).ToList()
        };
    }

    public async Task<long> CreateBuffetPurchaseAsync(BuffetPurchaseCreateDto dto, int companyId, int byUserId)
    {
        if (dto.Lines is null || dto.Lines.Count == 0)
            throw new InvalidOperationException("سبد خرید خالی است");

        if (dto.PaidTypeId <= 0)
            throw new InvalidOperationException("روش پرداخت را انتخاب کنید");

        var paidType = await _db.PaidTypes
            .FirstOrDefaultAsync(x => x.Id == dto.PaidTypeId && x.CompanyId == companyId && x.IsActive)
            ?? throw new InvalidOperationException("روش پرداخت معتبر نیست");

        var buffetType = await _db.TypeServices
            .Where(x => x.TypeServiceName != null && x.TypeServiceName.Contains("بوفه"))
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync()
            ?? await _db.TypeServices.OrderBy(x => x.Id).FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("نوع سرویس بوفه در سیستم تعریف نشده است");

        var itemIds = dto.Lines.Select(x => x.BuffetItemId).Distinct().ToList();
        var items = await _db.BuffetItems
            .Where(x => x.CompanyId == companyId && itemIds.Contains(x.Id) && x.IsActive == true)
            .ToListAsync();

        if (items.Count != itemIds.Count)
            throw new InvalidOperationException("برخی اقلام بوفه معتبر نیستند");

        var mergedLines = dto.Lines
            .Where(x => x.Quantity > 0)
            .GroupBy(x => x.BuffetItemId)
            .Select(g => new { BuffetItemId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        if (mergedLines.Count == 0)
            throw new InvalidOperationException("تعداد اقلام نامعتبر است");

        long total = 0;
        var detailPlans = new List<(BuffetItem Item, int Quantity, long LineTotal)>();

        foreach (var line in mergedLines)
        {
            var item = items.First(x => x.Id == line.BuffetItemId);
            if (line.Quantity > item.Quantity)
                throw new InvalidOperationException($"موجودی «{item.ItemName}» کافی نیست (موجود: {item.Quantity})");

            var lineTotal = item.SellingPrice * line.Quantity;
            total += lineTotal;
            detailPlans.Add((item, line.Quantity, lineTotal));
        }

        var paidDate = ParsePaidDate(dto.PaidDate ?? "");
        var description = "فروش بوفه: " + string.Join("، ", detailPlans.Select(p => $"{p.Item.ItemName} ×{p.Quantity}"));

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var credit = new Credit
            {
                ByUserId = byUserId,
                PriceAmount = total,
                Discount = 0,
                FinalPrice = total,
                PaidTypeId = paidType.Id,
                PaidDate = paidDate,
                HaveDetail = true,
                CreateDate = DateTime.Now,
                TypeId = buffetType.Id,
                TransactionNumber = dto.TransactionNumber?.Trim(),
                Description = description.Length > 200 ? description[..200] : description
            };

            _db.Credits.Add(credit);
            await _db.SaveChangesAsync();

            foreach (var plan in detailPlans)
            {
                _db.CreditDetails.Add(new CreditDetail
                {
                    CreditId = credit.Id,
                    BuffetItemId = plan.Item.Id,
                    Quantity = plan.Quantity,
                    Price = plan.LineTotal,
                    Discount = 0
                });

                plan.Item.Quantity -= plan.Quantity;
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return credit.Id;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<List<long>> CreateAsync(CreditCreateDto dto, int companyId, int byUserId)
    {
        if (dto.Quantity <= 0)
            throw new InvalidOperationException("تعداد باید بزرگ‌تر از صفر باشد");

        var customerId = await _memberService.ResolveCustomerIdAsync(
            dto.CustomerUserId,
            dto.CustomerMobile,
            dto.CustomerFirstName,
            dto.CustomerLastName,
            companyId);

        var service = await _db.CompanyServices
            .FirstOrDefaultAsync(x => x.Id == dto.CompanyServiceId && x.CompanyId == companyId && x.IsActive == true)
            ?? throw new InvalidOperationException("پکیج انتخاب‌شده معتبر نیست");

        var originalUnit = (long)service.Price;
        var saleUnit = dto.SalePricePerUnit > 0 ? dto.SalePricePerUnit : originalUnit;
        var discountPerRecord = originalUnit - saleUnit;
        if (discountPerRecord < 0) discountPerRecord = 0;

        var paidDate = ParsePaidDate(dto.PaidDate);
        var maxSessions = service.Session ?? 0;
        var sessionCount = dto.SessionsCount ?? maxSessions;
        var enrollmentStart = string.IsNullOrWhiteSpace(dto.EnrollmentStartDate)
            ? paidDate
            : ParsePaidDate(dto.EnrollmentStartDate);

        var durationDays = service.DurationDays ?? 0;
        var isOpenAccess = maxSessions <= 0 && durationDays > 0;

        if (maxSessions > 0)
        {
            if (sessionCount <= 0)
                throw new InvalidOperationException("تعداد جلسات باید بزرگ‌تر از صفر باشد");
            if (sessionCount > maxSessions)
                throw new InvalidOperationException($"حداکثر {maxSessions} جلسه برای این پکیج مجاز است");
        }
        else if (!isOpenAccess)
        {
            sessionCount = 0;
        }
        else
        {
            sessionCount = 0;
        }

        var createdIds = new List<long>();
        var enrolledForChat = new List<(int CompanyServiceId, int UserId)>();

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            for (var i = 0; i < dto.Quantity; i++)
            {
                UserCompanyService? enrollment = null;
                if (sessionCount > 0)
                {
                    var startDate = enrollmentStart;
                    var lastSessionDate = enrollmentStart;
                    var schedule = await _db.ClassSchedules
                        .Include(s => s.Days)
                        .AsNoTracking()
                        .FirstOrDefaultAsync(s => s.CompanyServiceId == service.Id);
                    if (schedule?.Days.Count > 0)
                    {
                        var dates = SessionScheduleHelper.BuildSessionDates(
                            startDate,
                            sessionCount,
                            schedule.Days.Select(d => (DayOfWeek)d.DayOfWeek).ToList());
                        if (dates.Count > 0)
                            lastSessionDate = dates[^1];
                    }

                    var endDate = service.DurationDays > 0
                        ? startDate.AddDays(service.DurationDays.Value)
                        : lastSessionDate.AddDays(7);

                    enrollment = new UserCompanyService
                    {
                        UserId = customerId,
                        CompanyServiceId = service.Id,
                        SessionsBuy = sessionCount,
                        SessionsLeft = sessionCount,
                        StartDate = startDate.ToDateTime(TimeOnly.MinValue),
                        EndDate = endDate.ToDateTime(TimeOnly.MaxValue),
                        Price = originalUnit,
                        Discount = (int)discountPerRecord,
                        FinalPrice = saleUnit,
                        PurchaseDate = DateTime.Now,
                        StatusId = 1,
                        PaymentStatus = "Paid",
                        ByuserId = byUserId
                    };
                    _db.UserCompanyServices.Add(enrollment);
                    await _db.SaveChangesAsync();

                    enrolledForChat.Add((service.Id, customerId));

                    await _userSessionService.GenerateSessionsAsync(
                        enrollment.Id, sessionCount, service.Id, enrollmentStart);
                }
                else if (isOpenAccess)
                {
                    var startDate = enrollmentStart;
                    var endDate = startDate.AddDays(durationDays);

                    enrollment = new UserCompanyService
                    {
                        UserId = customerId,
                        CompanyServiceId = service.Id,
                        SessionsBuy = 0,
                        SessionsLeft = 0,
                        StartDate = startDate.ToDateTime(TimeOnly.MinValue),
                        EndDate = endDate.ToDateTime(TimeOnly.MaxValue),
                        Price = originalUnit,
                        Discount = (int)discountPerRecord,
                        FinalPrice = saleUnit,
                        PurchaseDate = DateTime.Now,
                        StatusId = 1,
                        PaymentStatus = "Paid",
                        ByuserId = byUserId
                    };
                    _db.UserCompanyServices.Add(enrollment);
                    await _db.SaveChangesAsync();

                    enrolledForChat.Add((service.Id, customerId));
                }

                var credit = new Credit
                {
                    ByUserId = byUserId,
                    CustomerUserId = customerId,
                    UserCompanyServiceId = enrollment?.Id,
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

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }

        foreach (var (companyServiceId, userId) in enrolledForChat)
            await _chat.OnStudentEnrolledAsync(companyServiceId, userId);

        return createdIds;
    }

    public async Task<CreditBuffetDetailDto?> GetBuffetCreditDetailsAsync(long creditId, int companyId, int userId, bool isAdmin)
    {
        var credit = await _db.Credits
            .AsNoTracking()
            .Include(c => c.CompanyService)
            .Include(c => c.Bank)
            .Include(c => c.PaidType)
            .Include(c => c.Type)
            .Include(c => c.DiscountSite)
            .Include(c => c.CustomerUser)
            .Include(c => c.CreditDetails)
                .ThenInclude(d => d.BuffetItem)
            .FirstOrDefaultAsync(c => c.Id == creditId);

        if (credit is null)
            return null;

        if (!isAdmin && credit.ByUserId != userId)
            return null;

        var belongsToCompany =
            (credit.CompanyService != null && credit.CompanyService.CompanyId == companyId)
            || (credit.HaveDetail && credit.CreditDetails.Any(d => d.BuffetItem.CompanyId == companyId));

        if (!belongsToCompany)
            return null;

        var customerName = credit.CustomerUser is null
            ? null
            : string.Join(" ",
                new[] { credit.CustomerUser.FirstName, credit.CustomerUser.LastName }
                    .Where(s => !string.IsNullOrWhiteSpace(s)));

        return new CreditBuffetDetailDto
        {
            CreditId = credit.Id,
            HaveBuffetLines = credit.HaveDetail && credit.CreditDetails.Count > 0,
            ServiceName = credit.HaveDetail
                ? "بوفه"
                : credit.CompanyService?.ServiceName,
            TypeServiceName = credit.Type?.TypeServiceName,
            BankName = credit.Bank?.BankName,
            PaidTypeName = credit.PaidType?.PaidTypeName,
            SiteName = credit.DiscountSite?.SiteName,
            TransactionNumber = credit.TransactionNumber,
            PaidDate = credit.PaidDate?.ToString("yyyy-MM-dd"),
            CustomerName = string.IsNullOrWhiteSpace(customerName) ? null : customerName,
            PriceAmount = credit.PriceAmount ?? 0,
            Discount = credit.Discount ?? 0,
            Description = credit.Description,
            TotalFinalPrice = credit.FinalPrice ?? 0,
            Lines = credit.HaveDetail
                ? credit.CreditDetails
                    .OrderBy(d => d.Id)
                    .Select(d =>
                    {
                        var qty = d.Quantity ?? 0;
                        var linePrice = d.Price ?? 0;
                        return new CreditDetailLineDto
                        {
                            ItemName = d.BuffetItem.ItemName,
                            Unit = d.BuffetItem.Unit,
                            Quantity = qty,
                            UnitPrice = qty > 0 ? linePrice / qty : linePrice,
                            Price = linePrice,
                            Discount = d.Discount ?? 0
                        };
                    })
                    .ToList()
                : []
        };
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

    /// <summary>
    /// فاکتورهای عضویت باشگاه که قبل از پشتیبانی ثبت‌نام ساخته شده‌اند را به UserCompanyService وصل می‌کند.
    /// </summary>
    public async Task<int> BackfillOrphanOpenAccessEnrollmentsAsync(int companyId, int? companyServiceId = null)
    {
        var servicesQuery = _db.CompanyServices
            .Where(s => s.CompanyId == companyId
                        && (s.Session ?? 0) == 0
                        && (s.DurationDays ?? 0) > 0);

        if (companyServiceId is int sid)
            servicesQuery = servicesQuery.Where(s => s.Id == sid);

        var services = await servicesQuery.ToListAsync();
        if (services.Count == 0)
            return 0;

        var serviceById = services.ToDictionary(s => s.Id);
        var serviceIds = services.Select(s => s.Id).ToList();

        var orphanCredits = await _db.Credits
            .Where(c => c.CompanyServiceId != null
                        && serviceIds.Contains(c.CompanyServiceId.Value)
                        && c.UserCompanyServiceId == null
                        && c.CustomerUserId != null)
            .ToListAsync();

        var created = 0;
        foreach (var credit in orphanCredits)
        {
            if (!credit.CompanyServiceId.HasValue
                || !serviceById.TryGetValue(credit.CompanyServiceId.Value, out var service))
                continue;

            var durationDays = service.DurationDays ?? 0;
            if (durationDays <= 0)
                continue;

            var startDate = credit.PaidDate ?? DateOnly.FromDateTime(credit.CreateDate ?? DateTime.Now);
            var endDate = startDate.AddDays(durationDays);
            var discount = credit.Discount is > 0 and <= int.MaxValue ? (int)credit.Discount : 0;

            var enrollment = new UserCompanyService
            {
                UserId = credit.CustomerUserId,
                CompanyServiceId = service.Id,
                SessionsBuy = 0,
                SessionsLeft = 0,
                StartDate = startDate.ToDateTime(TimeOnly.MinValue),
                EndDate = endDate.ToDateTime(TimeOnly.MaxValue),
                Price = credit.PriceAmount ?? 0,
                Discount = discount,
                FinalPrice = credit.FinalPrice ?? 0,
                PurchaseDate = credit.CreateDate ?? DateTime.Now,
                StatusId = 1,
                PaymentStatus = "Paid",
                ByuserId = credit.ByUserId
            };

            _db.UserCompanyServices.Add(enrollment);
            await _db.SaveChangesAsync();

            credit.UserCompanyServiceId = enrollment.Id;
            await _db.SaveChangesAsync();
            created++;
        }

        return created;
    }
}
