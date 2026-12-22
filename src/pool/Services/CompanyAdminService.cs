using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using pool.Configuration;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class CompanyAdminService
{
    private readonly PoolManagerContext _db;
    private readonly IConfiguration _config;
    private readonly ChatIntegrationService _chat;
    private readonly CompanySubscriptionService _subscriptionService;
    private readonly SubscriptionOptions _subscriptionOptions;
    private readonly ILogger<CompanyAdminService> _logger;

    public CompanyAdminService(
        PoolManagerContext db,
        IConfiguration config,
        ChatIntegrationService chat,
        CompanySubscriptionService subscriptionService,
        IOptions<SubscriptionOptions> subscriptionOptions,
        ILogger<CompanyAdminService> logger)
    {
        _db = db;
        _config = config;
        _chat = chat;
        _subscriptionService = subscriptionService;
        _subscriptionOptions = subscriptionOptions.Value;
        _logger = logger;
    }

    public async Task<List<CompanyListItemDto>> GetListAsync(bool activeOnly = false)
    {
        var query = _db.Companies.AsNoTracking();
        if (activeOnly)
            query = query.Where(c => c.IsActive != false);

        var defaultRate = _subscriptionOptions.DefaultDailyDeductionRate;

        return await query
            .OrderByDescending(c => c.Id)
            .Select(c => new CompanyListItemDto
            {
                Id = c.Id,
                CompanyName = c.CompanyName ?? $"باشگاه #{c.Id}",
                Phone = c.Phone,
                Address = c.Address,
                Description = c.Description,
                Domains = _db.CompanyDomains.Where(d => d.CompanyId == c.Id).Select(d => d.Host).ToList(),
                IsActive = c.IsActive ?? false,
                ChatChannelId = c.ChatChannelId,
                DailyDeductionRate = _db.CompanySubscriptions
                    .Where(s => s.CompanyId == c.Id)
                    .Select(s => (decimal?)s.DailyDeductionRate)
                    .FirstOrDefault() ?? defaultRate,
                MembershipBalance = _db.CompanySubscriptions
                    .Where(s => s.CompanyId == c.Id)
                    .Select(s => (decimal?)s.MembershipBalance)
                    .FirstOrDefault() ?? 0,
                CreateDate = c.CreateDate,
                UserCount = _db.UserCompanies.Count(uc => uc.CompanyId == c.Id && uc.IsActive),
                TotalSales = _db.Credits
                    .Where(cr => cr.CompanyService != null && cr.CompanyService.CompanyId == c.Id)
                    .Sum(cr => (decimal?)(cr.FinalPrice ?? cr.PriceAmount ?? 0)) ?? 0,
                HasAdmin = _db.UserCompanies.Any(uc =>
                    uc.CompanyId == c.Id &&
                    uc.IsActive &&
                    uc.Role != null &&
                    uc.Role.RoleName == RoleNames.Admin),
                AdminMobile = _db.UserCompanies
                    .Where(uc =>
                        uc.CompanyId == c.Id &&
                        uc.IsActive &&
                        uc.Role != null &&
                        uc.Role.RoleName == RoleNames.Admin)
                    .Select(uc => uc.User.Mobile)
                    .FirstOrDefault(),
                AdminName = _db.UserCompanies
                    .Where(uc =>
                        uc.CompanyId == c.Id &&
                        uc.IsActive &&
                        uc.Role != null &&
                        uc.Role.RoleName == RoleNames.Admin)
                    .Select(uc => ((uc.User.FirstName ?? "") + " " + (uc.User.LastName ?? "")).Trim())
                    .FirstOrDefault()
            })
            .ToListAsync();
    }

    public async Task<CompanyListItemDto> CreateAsync(CompanyCreateDto dto, int createdByUserId)
    {
        var hosts = await CompanyHostContext.ValidateAsync(dto.Domains, 0, _db, _config);
        var name = dto.CompanyName.Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("نام باشگاه الزامی است");

        if (await _db.Companies.AnyAsync(c => c.CompanyName == name && c.IsActive != false))
            throw new InvalidOperationException("باشگاهی با این نام قبلاً ثبت شده است");

        var adminMobile = LoginIdentifierNormalizer.Normalize(dto.AdminMobile);
        if (string.IsNullOrWhiteSpace(adminMobile))
            throw new InvalidOperationException("شماره موبایل مدیر باشگاه الزامی است");

        if (!LoginIdentifierNormalizer.IsValidMobile(adminMobile))
            throw new InvalidOperationException("شماره موبایل مدیر باشگاه نامعتبر است");

        if (string.IsNullOrWhiteSpace(dto.AdminPassword))
            throw new InvalidOperationException("رمز عبور مدیر باشگاه الزامی است");

        await ClubAdminProvisioner.ValidateMobileForNewClubAdminAsync(_db, adminMobile);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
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

            _db.CompanyDomains.AddRange(hosts.Select(host => new CompanyDomain { Host = host, CompanyId = entity.Id }));

            var unitId = await UnitIdHelper.AllocateNextIdAsync(_db);
            _db.Units.Add(new Unit
            {
                Id = unitId,
                UnitName = UnitDefaults.PrimaryUnitName,
                CompanyId = entity.Id,
                IsActive = true
            });

            var dailyRate = dto.DailyDeductionRate > 0
                ? dto.DailyDeductionRate
                : _subscriptionOptions.DefaultDailyDeductionRate;

            // ۳۰ روز عضویت رایگان هنگام ساخت باشگاه توسط سوپر ادمین
            const int initialMembershipDays = SubscriptionDefaults.InitialFreeMembershipDays;
            var initialMembership = dailyRate * initialMembershipDays;

            _db.CompanySubscriptions.Add(new CompanySubscription
            {
                CompanyId = entity.Id,
                MembershipBalance = initialMembership,
                DailyDeductionRate = dailyRate,
                SmsBalance = 0,
                HasChat = false,
                HasBot = false,
                UpdatedAt = DateTime.Now
            });

            await _db.SaveChangesAsync();

            var adminResult = await ClubAdminProvisioner.EnsureClubAdminAsync(
                _db,
                adminMobile,
                dto.AdminPassword.Trim(),
                entity.Id,
                _logger);

            await transaction.CommitAsync();

            try
            {
                await _chat.OnStaffJoinedCompanyAsync(adminResult.UserId, entity.Id);
                await _chat.OnCompanyCreatedAsync(entity.Id, createdByUserId);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Chat integration failed after creating club {CompanyId}", entity.Id);
            }

            return await GetByIdAsync(entity.Id)
                ?? throw new InvalidOperationException("باشگاه ثبت شد اما در لیست یافت نشد");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            throw ex is DbUpdateException dbEx
                ? DbExceptionHelper.ToSaveException(dbEx)
                : ex;
        }
    }

    public async Task<CompanyListItemDto> UpdateAsync(CompanyUpdateDto dto)
    {
        if (dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.CompanyName))
            throw new InvalidOperationException("اطلاعات نامعتبر است");

        var entity = await _db.Companies.FirstOrDefaultAsync(c => c.Id == dto.Id)
            ?? throw new InvalidOperationException("باشگاه یافت نشد");

        var hosts = await CompanyHostContext.ValidateAsync(dto.Domains, dto.Id, _db, _config);
        var existingDomains = await _db.CompanyDomains.Where(d => d.CompanyId == dto.Id).ToListAsync();
        _db.CompanyDomains.RemoveRange(existingDomains.Where(d => !hosts.Contains(d.Host)));
        _db.CompanyDomains.AddRange(hosts.Where(h => !existingDomains.Any(d => d.Host == h))
            .Select(h => new CompanyDomain { Host = h, CompanyId = dto.Id }));

        entity.CompanyName = dto.CompanyName.Trim();
        entity.Description = dto.Description?.Trim();
        entity.Phone = dto.Phone?.Trim();
        entity.Address = dto.Address?.Trim();
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync();

        await _subscriptionService.EnsureCompanySubscriptionAsync(entity.Id);
        var dailyRate = dto.DailyDeductionRate > 0
            ? dto.DailyDeductionRate
            : _subscriptionOptions.DefaultDailyDeductionRate;
        await _subscriptionService.SetDailyDeductionRateAsync(entity.Id, dailyRate);

        return await GetByIdAsync(entity.Id)
            ?? throw new InvalidOperationException("باشگاه یافت نشد");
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

    private async Task<CompanyListItemDto?> GetByIdAsync(int companyId)
    {
        var list = await GetListAsync(activeOnly: false);
        return list.FirstOrDefault(c => c.Id == companyId);
    }
}
