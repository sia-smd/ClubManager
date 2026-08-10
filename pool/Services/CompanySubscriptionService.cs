using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using pool.Configuration;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class CompanySubscriptionService
{
    private readonly PoolManagerContext _db;
    private readonly SubscriptionOptions _options;
    private readonly ChatClubProvisioningService _chatProvisioning;
    private readonly ILogger<CompanySubscriptionService> _logger;

    public CompanySubscriptionService(
        PoolManagerContext db,
        IOptions<SubscriptionOptions> options,
        ChatClubProvisioningService chatProvisioning,
        ILogger<CompanySubscriptionService> logger)
    {
        _db = db;
        _options = options.Value;
        _chatProvisioning = chatProvisioning;
        _logger = logger;
    }

    public async Task<CompanySubscription> EnsureCompanySubscriptionAsync(int companyId)
    {
        var sub = await _db.CompanySubscriptions.FindAsync(companyId);
        if (sub is not null)
            return sub;

        sub = new CompanySubscription
        {
            CompanyId = companyId,
            MembershipBalance = 0,
            DailyDeductionRate = _options.DefaultDailyDeductionRate,
            SmsBalance = 0,
            HasChat = false,
            HasBot = false,
            UpdatedAt = DateTime.Now
        };
        _db.CompanySubscriptions.Add(sub);
        await _db.SaveChangesAsync();
        return sub;
    }

    public async Task<bool> HasActiveMembershipAsync(int companyId)
    {
        var sub = await _db.CompanySubscriptions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.CompanyId == companyId);
        return sub is not null && sub.MembershipBalance > 0;
    }

    public async Task<bool> HasChatAsync(int companyId)
    {
        var sub = await _db.CompanySubscriptions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.CompanyId == companyId);
        return sub?.HasChat == true;
    }

    public async Task<bool> HasBotAsync(int companyId)
    {
        var sub = await _db.CompanySubscriptions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.CompanyId == companyId);
        return sub?.HasBot == true;
    }

    public async Task<bool> HasSmsAsync(int companyId)
    {
        var sub = await _db.CompanySubscriptions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.CompanyId == companyId);
        return sub is not null && sub.SmsBalance > 0;
    }

    public async Task<CompanySubscriptionStatusDto> GetStatusAsync(int companyId)
    {
        await EnsureCompanySubscriptionAsync(companyId);

        var company = await _db.Companies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == companyId);

        var sub = await _db.CompanySubscriptions.AsNoTracking()
            .FirstAsync(s => s.CompanyId == companyId);

        var deductionsRaw = await _db.CompanyMembershipDeductions.AsNoTracking()
            .Where(d => d.CompanyId == companyId)
            .OrderByDescending(d => d.DeductionDate)
            .Take(100)
            .ToListAsync();

        var deductions = deductionsRaw.Select(d => new MembershipDeductionDto
        {
            Id = d.Id,
            Amount = d.Amount,
            BalanceAfter = d.BalanceAfter,
            DeductionDate = JalaliDateHelper.FormatDate(d.DeductionDate)
        }).ToList();

        var smsLogsRaw = await _db.CompanySmsLogs.AsNoTracking()
            .Include(l => l.SentByUser)
            .Where(l => l.CompanyId == companyId)
            .OrderByDescending(l => l.SentAt)
            .Take(100)
            .ToListAsync();

        var smsLogs = smsLogsRaw.Select(l => new SmsLogDto
        {
            Id = l.Id,
            RecipientMobile = l.RecipientMobile,
            MessageBody = l.MessageBody,
            SmsUnits = l.SmsUnits,
            SentAt = JalaliDateHelper.FormatDateTime(l.SentAt),
            SentByName = l.SentByUser != null
                ? ((l.SentByUser.FirstName ?? "") + " " + (l.SentByUser.LastName ?? "")).Trim()
                : null
        }).ToList();

        var chatPurchases = await GetChatPurchaseHistoryAsync(companyId);

        var catalog = await GetActiveCatalogItemsAsync();
        var packages = await GetActivePackagesAsync();

        return new CompanySubscriptionStatusDto
        {
            CompanyId = companyId,
            CompanyName = company?.CompanyName ?? $"شرکت {companyId}",
            MembershipBalance = sub.MembershipBalance,
            DailyDeductionRate = sub.DailyDeductionRate,
            SmsBalance = sub.SmsBalance,
            HasChat = sub.HasChat,
            HasBot = sub.HasBot,
            MembershipActive = sub.MembershipBalance > 0,
            Deductions = deductions,
            SmsLogs = smsLogs,
            ChatPurchases = chatPurchases,
            CatalogItems = catalog,
            Packages = packages
        };
    }

    public async Task SetDailyDeductionRateAsync(int companyId, decimal rate)
    {
        if (rate < 0)
            throw new InvalidOperationException("نرخ کسر روزانه نامعتبر است");

        var sub = await EnsureCompanySubscriptionAsync(companyId);
        sub.DailyDeductionRate = rate;
        sub.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
    }

    public async Task<SubscriptionPurchaseResultDto> PurchaseCatalogItemAsync(
        int companyId, int catalogItemId, int? userId)
    {
        var item = await _db.SubscriptionCatalogItems
            .FirstOrDefaultAsync(i => i.Id == catalogItemId && i.IsActive);
        if (item is null)
            return FailPurchase("آیتم اشتراک یافت نشد");

        // جلوگیری از خرید تکراری ربات وقتی قبلاً فعال است
        if (item.ItemType == SubscriptionItemType.Bot || item.EnablesBot)
        {
            var existing = await _db.CompanySubscriptions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.CompanyId == companyId);
            if (existing?.HasBot == true)
            {
                var already = await SafeGetStatusAsync(companyId);
                return new SubscriptionPurchaseResultDto
                {
                    Success = true,
                    Message = "اشتراک ربات از قبل فعال است. توکن را از بخش ثبت توکن وارد کنید.",
                    Status = already
                };
            }
        }

        await ApplyCatalogItemAsync(companyId, item, userId, item.Name, item.Price);
        if (item.ItemType == SubscriptionItemType.Chat)
            await TryProvisionChatAsync(companyId);

        // بعد از ذخیره، وضعیت سبک برگردان — GetStatus سنگین ممکن است بعد از خرید مشکل بسازد
        CompanySubscriptionStatusDto status;
        try
        {
            var sub = await _db.CompanySubscriptions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.CompanyId == companyId);
            status = new CompanySubscriptionStatusDto
            {
                CompanyId = companyId,
                HasBot = sub?.HasBot ?? (item.ItemType == SubscriptionItemType.Bot || item.EnablesBot),
                HasChat = sub?.HasChat ?? false,
                SmsBalance = sub?.SmsBalance ?? 0,
                MembershipBalance = sub?.MembershipBalance ?? 0,
                DailyDeductionRate = sub?.DailyDeductionRate ?? 0,
                MembershipActive = (sub?.MembershipBalance ?? 0) > 0
            };
        }
        catch
        {
            status = new CompanySubscriptionStatusDto
            {
                CompanyId = companyId,
                HasBot = item.ItemType == SubscriptionItemType.Bot || item.EnablesBot
            };
        }

        return new SubscriptionPurchaseResultDto
        {
            Success = true,
            Message = item.ItemType == SubscriptionItemType.Bot || item.EnablesBot
                ? "خرید اشتراک ربات انجام شد. توکن را از باکس زیر ثبت کنید."
                : "خرید با موفقیت انجام شد (موقت)",
            Status = status
        };
    }

    public async Task<SubscriptionPurchaseResultDto> PurchasePackageAsync(
        int companyId, int packageId, int? userId)
    {
        var package = await _db.SubscriptionPackages
            .Include(p => p.Items)
            .ThenInclude(i => i.CatalogItem)
            .FirstOrDefaultAsync(p => p.Id == packageId && p.IsActive);

        if (package is null)
            return FailPurchase("بسته اشتراک یافت نشد");

        var sub = await EnsureCompanySubscriptionAsync(companyId);
        var basePricing = await _db.SubscriptionBasePricings.AsNoTracking().FirstOrDefaultAsync()
            ?? new SubscriptionBasePricing
            {
                MembershipUnitCredit = 1_000_000,
                SmsUnitPrice = 25_000,
                ChatUnitPricePerDay = 333_333,
                BotUnitPrice = 10_000_000
            };

        var chatActivated = false;
        foreach (var line in package.Items)
        {
            if (line.CatalogItem is { IsActive: false })
                continue;

            var itemType = line.ItemType != 0
                ? line.ItemType
                : line.CatalogItem?.ItemType ?? SubscriptionItemType.Daily;

            var (credit, smsQty, enablesChat, enablesBot) = SubscriptionPricingHelper.CalcLineBenefits(
                itemType, line.Quantity, basePricing);

            sub.MembershipBalance += credit;
            sub.SmsBalance += smsQty;
            if (enablesChat)
            {
                sub.HasChat = true;
                chatActivated = true;
            }
            if (enablesBot)
                sub.HasBot = true;
        }

        sub.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        _db.CompanySubscriptionPurchases.Add(new CompanySubscriptionPurchase
        {
            CompanyId = companyId,
            PackageId = package.Id,
            Description = package.Name,
            Amount = package.Price,
            PurchasedByUserId = userId,
            PurchasedAt = DateTime.Now
        });
        await _db.SaveChangesAsync();

        if (chatActivated)
            await TryProvisionChatAsync(companyId);

        var status = await SafeGetStatusAsync(companyId);
        return new SubscriptionPurchaseResultDto
        {
            Success = true,
            Message = status.HasBot
                ? "خرید بسته انجام شد. اگر اشتراک ربات فعال شد، توکن را ثبت کنید."
                : "خرید بسته با موفقیت انجام شد (موقت)",
            Status = status
        };
    }

    public async Task<SendSmsResultDto> SendSmsAsync(int companyId, SendSmsRequestDto dto, int? userId)
    {
        if (string.IsNullOrWhiteSpace(dto.MessageBody))
            return new SendSmsResultDto { Success = false, Message = "متن پیامک الزامی است" };

        var sub = await EnsureCompanySubscriptionAsync(companyId);
        var mobiles = new List<string>();

        if (dto.UserIds.Count > 0)
        {
            var fromUsers = await _db.UserCompanies.AsNoTracking()
                .Where(uc => uc.CompanyId == companyId && uc.IsActive && dto.UserIds.Contains(uc.UserId))
                .Select(uc => uc.User.Mobile)
                .ToListAsync();

            foreach (var m in fromUsers)
            {
                var normalized = NormalizeMobile(m);
                if (!string.IsNullOrWhiteSpace(normalized))
                    mobiles.Add(normalized);
            }
        }

        var manual = NormalizeMobile(dto.RecipientMobile);
        if (!string.IsNullOrWhiteSpace(manual))
            mobiles.Add(manual);

        mobiles = mobiles.Distinct(StringComparer.Ordinal).ToList();
        if (mobiles.Count == 0)
            return new SendSmsResultDto { Success = false, Message = "حداقل یک گیرنده معتبر انتخاب کنید" };

        if (sub.SmsBalance < mobiles.Count)
            return new SendSmsResultDto
            {
                Success = false,
                Message = $"اعتبار پیامک کافی نیست. نیاز: {mobiles.Count} — موجود: {sub.SmsBalance}"
            };

        foreach (var mobile in mobiles)
        {
            _db.CompanySmsLogs.Add(new CompanySmsLog
            {
                CompanyId = companyId,
                RecipientMobile = mobile,
                MessageBody = dto.MessageBody.Trim(),
                SmsUnits = 1,
                SentAt = DateTime.Now,
                SentByUserId = userId
            });
        }

        sub.SmsBalance -= mobiles.Count;
        sub.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return new SendSmsResultDto
        {
            Success = true,
            SentCount = mobiles.Count,
            Message = mobiles.Count == 1
                ? "پیامک ثبت شد (ارسال واقعی به‌زودی فعال می‌شود)"
                : $"{mobiles.Count} پیامک ثبت شد (ارسال واقعی به‌زودی فعال می‌شود)"
        };
    }

    public async Task<SmsHistoryResultDto> GetSmsHistoryAsync(int companyId, SmsHistoryFilterDto filter)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize <= 0 ? 20 : filter.PageSize, 1, 100);

        var q = _db.CompanySmsLogs.AsNoTracking()
            .Include(l => l.SentByUser)
            .Where(l => l.CompanyId == companyId);

        var phone = (filter.Phone ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(phone))
        {
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            if (digits.Length > 0)
                q = q.Where(l => l.RecipientMobile != null && l.RecipientMobile.Contains(digits));
        }

        var queryText = (filter.Query ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(queryText))
            q = q.Where(l => l.MessageBody != null && l.MessageBody.Contains(queryText));

        if (filter.SentByUserId is > 0)
            q = q.Where(l => l.SentByUserId == filter.SentByUserId);

        var from = DateParseHelper.TryParseToDateOnly(filter.FromDate);
        if (from.HasValue)
        {
            var fromDt = from.Value.ToDateTime(TimeOnly.MinValue);
            q = q.Where(l => l.SentAt >= fromDt);
        }

        var to = DateParseHelper.TryParseToDateOnly(filter.ToDate);
        if (to.HasValue)
        {
            var toDt = to.Value.ToDateTime(new TimeOnly(23, 59, 59));
            q = q.Where(l => l.SentAt <= toDt);
        }

        var total = await q.CountAsync();
        var rows = await q
            .OrderByDescending(l => l.SentAt)
            .ThenByDescending(l => l.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var senderIds = await _db.CompanySmsLogs.AsNoTracking()
            .Where(l => l.CompanyId == companyId && l.SentByUserId != null)
            .Select(l => l.SentByUserId!.Value)
            .Distinct()
            .ToListAsync();

        var senders = await _db.Users.AsNoTracking()
            .Where(u => senderIds.Contains(u.Id))
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new LookupItemDto
            {
                Id = u.Id,
                Name = ((u.FirstName ?? "") + " " + (u.LastName ?? "")).Trim()
            })
            .ToListAsync();

        foreach (var s in senders.Where(x => string.IsNullOrWhiteSpace(x.Name)))
            s.Name = $"کاربر {s.Id}";

        var sub = await EnsureCompanySubscriptionAsync(companyId);

        return new SmsHistoryResultDto
        {
            Items = rows.Select(l => new SmsLogDto
            {
                Id = l.Id,
                RecipientMobile = l.RecipientMobile,
                MessageBody = l.MessageBody,
                SmsUnits = l.SmsUnits,
                SentAt = JalaliDateHelper.FormatDateTime(l.SentAt),
                SentByName = l.SentByUser is null
                    ? null
                    : ((l.SentByUser.FirstName ?? "") + " " + (l.SentByUser.LastName ?? "")).Trim()
            }).ToList(),
            Total = total,
            Page = page,
            PageSize = pageSize,
            SmsBalance = sub.SmsBalance,
            Senders = senders
        };
    }

    public async Task<List<string>> ResolveSmsMobilesAsync(int companyId, SendSmsRequestDto dto)
    {
        var mobiles = new List<string>();

        if (dto.UserIds.Count > 0)
        {
            var fromUsers = await _db.UserCompanies.AsNoTracking()
                .Where(uc => uc.CompanyId == companyId && uc.IsActive && dto.UserIds.Contains(uc.UserId))
                .Select(uc => uc.User.Mobile)
                .ToListAsync();

            foreach (var m in fromUsers)
            {
                var normalized = NormalizeMobile(m);
                if (!string.IsNullOrWhiteSpace(normalized))
                    mobiles.Add(normalized);
            }
        }

        var manual = NormalizeMobile(dto.RecipientMobile);
        if (!string.IsNullOrWhiteSpace(manual))
            mobiles.Add(manual);

        return mobiles.Distinct(StringComparer.Ordinal).ToList();
    }

    public async Task<List<(string Phone, string Text)>> ResolvePersonalizedMobilesAsync(
        int companyId,
        List<PersonalizedSmsItemDto> items)
    {
        if (items is not { Count: > 0 })
            return [];

        var userIds = items.Select(i => i.UserId).Distinct().ToList();
        var mobilesByUser = await _db.UserCompanies.AsNoTracking()
            .Where(uc => uc.CompanyId == companyId && uc.IsActive && userIds.Contains(uc.UserId))
            .Select(uc => new { uc.UserId, uc.User.Mobile })
            .ToListAsync();

        var mobileMap = new Dictionary<int, string>();
        foreach (var row in mobilesByUser)
        {
            var normalized = NormalizeMobile(row.Mobile);
            if (!string.IsNullOrWhiteSpace(normalized) && !mobileMap.ContainsKey(row.UserId))
                mobileMap[row.UserId] = normalized;
        }

        var prepared = new List<(string Mobile, string Body)>();
        foreach (var item in items)
        {
            if (!mobileMap.TryGetValue(item.UserId, out var mobile))
                continue;
            var body = (item.MessageBody ?? "").Trim();
            if (string.IsNullOrWhiteSpace(body))
                continue;
            prepared.Add((mobile, body));
        }

        return prepared
            .GroupBy(x => x.Mobile)
            .Select(g => g.Last())
            .ToList();
    }

    public async Task<SendSmsResultDto> SendPersonalizedSmsAsync(
        int companyId,
        List<PersonalizedSmsItemDto> items,
        int? userId)
    {
        if (items is not { Count: > 0 })
            return new SendSmsResultDto { Success = false, Message = "حداقل یک گیرنده انتخاب کنید" };

        var sub = await EnsureCompanySubscriptionAsync(companyId);
        var userIds = items.Select(i => i.UserId).Distinct().ToList();
        var mobilesByUser = await _db.UserCompanies.AsNoTracking()
            .Where(uc => uc.CompanyId == companyId && uc.IsActive && userIds.Contains(uc.UserId))
            .Select(uc => new { uc.UserId, uc.User.Mobile })
            .ToListAsync();

        var mobileMap = new Dictionary<int, string>();
        foreach (var row in mobilesByUser)
        {
            var normalized = NormalizeMobile(row.Mobile);
            if (!string.IsNullOrWhiteSpace(normalized) && !mobileMap.ContainsKey(row.UserId))
                mobileMap[row.UserId] = normalized;
        }

        var prepared = new List<(string Mobile, string Body)>();
        foreach (var item in items)
        {
            if (!mobileMap.TryGetValue(item.UserId, out var mobile))
                continue;
            var body = (item.MessageBody ?? "").Trim();
            if (string.IsNullOrWhiteSpace(body))
                continue;
            prepared.Add((mobile, body));
        }

        // یک پیامک به‌ازای هر UserId (اگر چندبار آمده باشد آخرین متن)
        prepared = prepared
            .GroupBy(x => x.Mobile)
            .Select(g => g.Last())
            .ToList();

        if (prepared.Count == 0)
            return new SendSmsResultDto { Success = false, Message = "گیرنده معتبری با موبایل یافت نشد" };

        if (sub.SmsBalance < prepared.Count)
            return new SendSmsResultDto
            {
                Success = false,
                Message = $"اعتبار پیامک کافی نیست. نیاز: {prepared.Count} — موجود: {sub.SmsBalance}"
            };

        foreach (var (mobile, body) in prepared)
        {
            _db.CompanySmsLogs.Add(new CompanySmsLog
            {
                CompanyId = companyId,
                RecipientMobile = mobile,
                MessageBody = body,
                SmsUnits = 1,
                SentAt = DateTime.Now,
                SentByUserId = userId
            });
        }

        sub.SmsBalance -= prepared.Count;
        sub.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return new SendSmsResultDto
        {
            Success = true,
            SentCount = prepared.Count,
            Message = prepared.Count == 1
                ? "پیامک ثبت شد (ارسال واقعی به‌زودی فعال می‌شود)"
                : $"{prepared.Count} پیامک ثبت شد (ارسال واقعی به‌زودی فعال می‌شود)"
        };
    }

    private static string? NormalizeMobile(string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile)) return null;
        var digits = new string(mobile.Where(char.IsDigit).ToArray());
        if (digits.Length == 10 && digits.StartsWith('9'))
            return "0" + digits;
        if (digits.Length == 11 && digits.StartsWith("09"))
            return digits;
        return null;
    }

    public async Task RunDailyDeductionsAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var companies = await _db.CompanySubscriptions
            .Where(s => s.MembershipBalance > 0)
            .ToListAsync(ct);

        foreach (var sub in companies)
        {
            if (sub.LastDailyDeductionDate >= today)
                continue;

            var amount = sub.DailyDeductionRate;
            if (amount <= 0)
                continue;

            sub.MembershipBalance = Math.Max(0, sub.MembershipBalance - amount);
            sub.LastDailyDeductionDate = today;
            sub.UpdatedAt = DateTime.Now;

            _db.CompanyMembershipDeductions.Add(new CompanyMembershipDeduction
            {
                CompanyId = sub.CompanyId,
                Amount = amount,
                BalanceAfter = sub.MembershipBalance,
                DeductionDate = today,
                CreatedAt = DateTime.Now
            });
        }

        await _db.SaveChangesAsync(ct);
    }

    private async Task ApplyCatalogItemAsync(
        int companyId,
        SubscriptionCatalogItem item,
        int? userId,
        string description,
        decimal amount)
    {
        var sub = await EnsureCompanySubscriptionAsync(companyId);

        switch (item.ItemType)
        {
            case SubscriptionItemType.Daily:
                sub.MembershipBalance += item.MembershipCredit > 0 ? item.MembershipCredit : item.Price;
                break;
            case SubscriptionItemType.Sms:
                sub.SmsBalance += item.SmsQuantity;
                break;
            case SubscriptionItemType.Chat:
                sub.HasChat = true;
                break;
            case SubscriptionItemType.Bot:
                sub.HasBot = true;
                break;
        }

        sub.UpdatedAt = DateTime.Now;

        _db.CompanySubscriptionPurchases.Add(new CompanySubscriptionPurchase
        {
            CompanyId = companyId,
            CatalogItemId = item.Id,
            Description = description,
            Amount = amount > 0 ? amount : item.Price,
            PurchasedByUserId = userId,
            PurchasedAt = DateTime.Now
        });

        await _db.SaveChangesAsync();
    }

    private async Task TryProvisionChatAsync(int companyId, CancellationToken ct = default)
    {
        try
        {
            await _chatProvisioning.ProvisionCompanyAsync(companyId, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Chat provisioning failed for company {CompanyId} after subscription purchase", companyId);
        }
    }

    private async Task<CompanySubscriptionStatusDto> SafeGetStatusAsync(int companyId)
    {
        try
        {
            return await GetStatusAsync(companyId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GetStatus failed after purchase for company {CompanyId}", companyId);
            var sub = await _db.CompanySubscriptions.AsNoTracking()
                .FirstOrDefaultAsync(s => s.CompanyId == companyId);
            return new CompanySubscriptionStatusDto
            {
                CompanyId = companyId,
                CompanyName = $"شرکت {companyId}",
                MembershipBalance = sub?.MembershipBalance ?? 0,
                DailyDeductionRate = sub?.DailyDeductionRate ?? 0,
                SmsBalance = sub?.SmsBalance ?? 0,
                HasChat = sub?.HasChat ?? false,
                HasBot = sub?.HasBot ?? false,
                MembershipActive = (sub?.MembershipBalance ?? 0) > 0
            };
        }
    }

    private async Task<List<ChatPurchaseDto>> GetChatPurchaseHistoryAsync(int companyId)
    {
        var purchases = await _db.CompanySubscriptionPurchases.AsNoTracking()
            .Include(p => p.CatalogItem)
            .Include(p => p.Package)
            .ThenInclude(pkg => pkg!.Items)
            .ThenInclude(i => i.CatalogItem)
            .Where(p => p.CompanyId == companyId)
            .OrderByDescending(p => p.PurchasedAt)
            .Take(100)
            .ToListAsync();

        return purchases
            .Where(IsChatPurchase)
            .Select(p => new ChatPurchaseDto
            {
                Id = p.Id,
                PurchasedAt = JalaliDateHelper.FormatDateTime(p.PurchasedAt),
                Amount = p.Amount,
                Description = p.Description,
                PurchaseType = p.PackageId is not null ? "بسته ترکیبی" : "خرید تکی"
            })
            .ToList();
    }

    private static bool IsChatPurchase(CompanySubscriptionPurchase purchase)
    {
        if (purchase.CatalogItem?.ItemType == SubscriptionItemType.Chat)
            return true;

        if (purchase.Package?.Items.Any(i =>
                i.ItemType == SubscriptionItemType.Chat ||
                i.CatalogItem?.ItemType == SubscriptionItemType.Chat) == true)
            return true;

        return false;
    }

    private async Task<List<SubscriptionCatalogItemDto>> GetActiveCatalogItemsAsync()
    {
        var items = await _db.SubscriptionCatalogItems.AsNoTracking()
            .Where(i => i.IsActive)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.Name)
            .ToListAsync();

        return items.Select(MapCatalogItem).ToList();
    }

    private async Task<List<SubscriptionPackageDto>> GetActivePackagesAsync()
    {
        var packages = await _db.SubscriptionPackages.AsNoTracking()
            .Include(p => p.Items)
            .ThenInclude(i => i.CatalogItem)
            .Where(p => p.IsActive)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Name)
            .ToListAsync();

        return packages.Select(p => new SubscriptionPackageDto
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
        }).ToList();
    }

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

    private static string GetItemTypeName(SubscriptionItemType type) => type switch
    {
        SubscriptionItemType.Daily => "روزانه / عضویت",
        SubscriptionItemType.Sms => "پیامک",
        SubscriptionItemType.Chat => "چت",
        SubscriptionItemType.Bot => "ربات",
        _ => type.ToString()
    };

    private static SubscriptionPurchaseResultDto FailPurchase(string message) => new()
    {
        Success = false,
        Message = message
    };
}
