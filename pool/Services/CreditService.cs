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
                    ? BuffetLabels.DisplayName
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
            .Where(x => x.TypeServiceName != null && (
                x.TypeServiceName.Contains(BuffetLabels.TypeNameMarker)
                || x.TypeServiceName.Contains(BuffetLabels.LegacyTypeNameMarker)))
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync()
            ?? await _db.TypeServices.OrderBy(x => x.Id).FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("نوع سرویس فروشگاه در سیستم تعریف نشده است");

        var itemIds = dto.Lines.Select(x => x.BuffetItemId).Distinct().ToList();
        var items = await _db.BuffetItems
            .Where(x => x.CompanyId == companyId && itemIds.Contains(x.Id) && x.IsActive == true)
            .ToListAsync();

        if (items.Count != itemIds.Count)
            throw new InvalidOperationException("برخی اقلام فروشگاه معتبر نیستند");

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
        var description = BuffetLabels.SaleDescriptionPrefix + string.Join("، ", detailPlans.Select(p => $"{p.Item.ItemName} ×{p.Quantity}"));

        int? customerId = null;
        var hasCustomer =
            (dto.CustomerUserId is int cuid && cuid > 0)
            || !string.IsNullOrWhiteSpace(dto.CustomerMobile);
        if (hasCustomer)
        {
            customerId = await _memberService.ResolveCustomerIdAsync(
                dto.CustomerUserId,
                dto.CustomerMobile,
                dto.CustomerFirstName,
                dto.CustomerLastName,
                companyId);
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var credit = new Credit
            {
                ByUserId = byUserId,
                CustomerUserId = customerId,
                PriceAmount = total,
                Discount = 0,
                FinalPrice = total,
                PaidTypeId = paidType.Id,
                PaidDate = paidDate,
                HaveDetail = true,
                CreateDate = DateTime.Now,
                TypeId = buffetType.Id,
                TransactionNumber = dto.TransactionNumber?.Trim(),
                Description = description.Length > CreditConstraints.MaxDescriptionLength
                    ? description[..CreditConstraints.MaxDescriptionLength]
                    : description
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

        // مبلغ پرداختی الان؛ اگر ارسال نشود = پرداخت کامل قیمت دوره
        var paidAmount = dto.PaidAmount ?? saleUnit;
        if (paidAmount < 0)
            throw new InvalidOperationException("مبلغ پرداختی نمی‌تواند منفی باشد");

        var paidDate = ParsePaidDate(dto.PaidDate);
        var maxSessions = service.Session ?? 0;
        var durationDays = service.DurationDays ?? 0;
        var isSessionPackage = maxSessions > 0;
        var isOpenAccess = !isSessionPackage && durationDays > 0;
        var packageStart = service.StartDate;
        var packageEnd = service.EndDate;

        if (isSessionPackage || isOpenAccess)
        {
            if (packageEnd < packageStart || packageStart == default)
                throw new InvalidOperationException("تاریخ شروع و پایان پکیج نامعتبر است؛ ابتدا پکیج را ویرایش کنید");
        }

        var createdIds = new List<long>();
        var enrolledForChat = new List<(int CompanyServiceId, int UserId)>();

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            for (var i = 0; i < dto.Quantity; i++)
            {
                UserCompanyService? enrollment = null;
                if (isSessionPackage)
                {
                    enrollment = new UserCompanyService
                    {
                        UserId = customerId,
                        CompanyServiceId = service.Id,
                        SessionsBuy = 0,
                        SessionsLeft = 0,
                        StartDate = packageStart.ToDateTime(TimeOnly.MinValue),
                        EndDate = packageEnd.ToDateTime(TimeOnly.MaxValue),
                        Price = originalUnit,
                        Discount = (int)discountPerRecord,
                        FinalPrice = saleUnit,
                        PurchaseDate = DateTime.Now,
                        StatusId = EnrollmentStatus.Active,
                        PaymentStatus = EnrollmentPaymentStatus.Paid,
                        ByuserId = byUserId
                    };
                    _db.UserCompanyServices.Add(enrollment);
                    await _db.SaveChangesAsync();

                    var sessionCount = await _userSessionService.GenerateSessionsInPackageRangeAsync(
                        enrollment.Id, service.Id, packageStart, packageEnd);

                    enrollment.SessionsBuy = sessionCount;
                    enrollment.SessionsLeft = sessionCount;
                    await _db.SaveChangesAsync();

                    enrolledForChat.Add((service.Id, customerId));
                }
                else if (isOpenAccess)
                {
                    enrollment = new UserCompanyService
                    {
                        UserId = customerId,
                        CompanyServiceId = service.Id,
                        SessionsBuy = 0,
                        SessionsLeft = 0,
                        StartDate = packageStart.ToDateTime(TimeOnly.MinValue),
                        EndDate = packageEnd.ToDateTime(TimeOnly.MaxValue),
                        Price = originalUnit,
                        Discount = (int)discountPerRecord,
                        FinalPrice = saleUnit,
                        PurchaseDate = DateTime.Now,
                        StatusId = EnrollmentStatus.Active,
                        PaymentStatus = EnrollmentPaymentStatus.Paid,
                        ByuserId = byUserId
                    };
                    _db.UserCompanyServices.Add(enrollment);
                    await _db.SaveChangesAsync();

                    enrolledForChat.Add((service.Id, customerId));
                }

                if (enrollment is not null)
                {
                    // Amount = پرداختی − مبلغ دوره ؛ اگر کمتر پرداخته شده منفی = بدهی
                    _db.UserPayments.Add(new UserPayment
                    {
                        UserId = customerId,
                        UserCompanyServiceId = enrollment.Id,
                        Amount = paidAmount - saleUnit,
                        CreateDate = DateTime.Now
                    });
                    await _db.SaveChangesAsync();
                }

                var credit = new Credit
                {
                    ByUserId = byUserId,
                    CustomerUserId = customerId,
                    UserCompanyServiceId = enrollment?.Id,
                    PriceAmount = originalUnit,
                    Discount = discountPerRecord,
                    FinalPrice = paidAmount,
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
                ? BuffetLabels.DisplayName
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

    public async Task<List<MyStorePurchaseListItemDto>> GetMyStorePurchasesAsync(int userId, int companyId)
    {
        var credits = await _db.Credits
            .AsNoTracking()
            .Include(c => c.PaidType)
            .Include(c => c.CreditDetails)
                .ThenInclude(d => d.BuffetItem)
            .Where(c =>
                c.CustomerUserId == userId
                && c.HaveDetail
                && c.CreditDetails.Any(d => d.BuffetItem.CompanyId == companyId))
            .OrderByDescending(c => c.CreateDate)
            .ThenByDescending(c => c.Id)
            .ToListAsync();

        return credits.Select(c => new MyStorePurchaseListItemDto
        {
            CreditId = c.Id,
            PaidDate = c.PaidDate?.ToString("yyyy-MM-dd"),
            CreateDate = c.CreateDate?.ToString("yyyy-MM-dd HH:mm"),
            TotalFinalPrice = c.FinalPrice ?? 0,
            PaidTypeName = c.PaidType?.PaidTypeName,
            Description = c.Description,
            Lines = c.CreditDetails
                .OrderBy(d => d.Id)
                .Select(d =>
                {
                    var qty = d.Quantity ?? 0;
                    var linePrice = d.Price ?? 0;
                    return new MyStorePurchaseLineDto
                    {
                        ItemName = d.BuffetItem.ItemName,
                        Unit = d.BuffetItem.Unit,
                        Quantity = qty,
                        UnitPrice = qty > 0 ? linePrice / qty : linePrice,
                        LineTotal = linePrice
                    };
                })
                .ToList()
        }).ToList();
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
