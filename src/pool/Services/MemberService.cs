using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class MemberService
{
    private readonly PoolManagerContext _db;
    private readonly ChatIntegrationService _chat;

    public MemberService(PoolManagerContext db, ChatIntegrationService chat)
    {
        _db = db;
        _chat = chat;
    }

    public async Task<CustomerLookupResultDto> LookupByMobileAsync(string mobile, int companyId)
    {
        var normalized = NormalizeMobile(mobile);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new InvalidOperationException("شماره موبایل نامعتبر است");

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Mobile == normalized || u.Username == normalized);

        if (user is null)
            return new CustomerLookupResultDto { Found = false, Mobile = normalized };

        await EnsureClubMemberLinkAsync(user.Id, companyId);

        return new CustomerLookupResultDto
        {
            Found = true,
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Mobile = user.Mobile,
            NationalId = user.NationalId
        };
    }

    public async Task<CustomerLookupResultDto> FindOrCreateAsync(CustomerCreateDto dto, int companyId)
    {
        var normalized = NormalizeMobile(dto.Mobile);
        if (string.IsNullOrWhiteSpace(normalized))
            throw new InvalidOperationException("شماره موبایل الزامی است");

        var existing = await LookupByMobileAsync(normalized, companyId);
        if (existing.Found)
            return existing;

        if (string.IsNullOrWhiteSpace(dto.FirstName) || string.IsNullOrWhiteSpace(dto.LastName))
            throw new InvalidOperationException("نام و نام خانوادگی الزامی است");

        var password = normalized;
        var user = new User
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Mobile = normalized,
            Username = normalized,
            NationalId = normalized,
            Password = PasswordHasher.ToMd5HexUnicode(password),
            RealPass = password,
            IsActive = true,
            CreateDate = DateTime.Now
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await EnsureClubMemberLinkAsync(user.Id, companyId);

        return new CustomerLookupResultDto
        {
            Found = true,
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Mobile = user.Mobile
        };
    }

    public async Task<int> ResolveCustomerIdAsync(
        int? customerUserId,
        string? mobile,
        string? firstName,
        string? lastName,
        int companyId)
    {
        if (customerUserId is int id && id > 0)
        {
            await EnsureClubMemberLinkAsync(id, companyId);
            return id;
        }

        var result = await FindOrCreateAsync(new CustomerCreateDto
        {
            Mobile = mobile ?? "",
            FirstName = firstName ?? "",
            LastName = lastName ?? ""
        }, companyId);

        return result.UserId ?? throw new InvalidOperationException("ثبت مشتری ناموفق بود");
    }

    /// <returns>true if a new UserCompany row was created.</returns>
    private async Task<bool> EnsureClubMemberLinkAsync(int userId, int companyId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null || user.IsSuperAdmin)
            return false;

        var company = await _db.Companies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == companyId);
        if (company is null || company.IsActive == false)
            throw new InvalidOperationException("باشگاه انتخاب‌شده معتبر نیست");

        var existingLink = await _db.UserCompanies
            .FirstOrDefaultAsync(uc => uc.UserId == userId && uc.CompanyId == companyId);

        if (existingLink is not null)
        {
            if (!existingLink.IsActive)
            {
                existingLink.IsActive = true;
                await _db.SaveChangesAsync();
                await _chat.OnMemberJoinedCompanyAsync(userId, companyId);
            }

            return false;
        }

        var memberRoleId = await _db.Roles
            .Where(r => r.RoleName == RoleNames.Member && r.IsActive != false)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("نقش «عضو» در سیستم تعریف نشده است");

        var unitId = await _db.Units
            .Where(u => u.CompanyId == companyId && (u.IsActive == null || u.IsActive == true))
            .OrderBy(u => u.Id)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync()
            ?? throw new InvalidOperationException("واحد سازمانی برای این باشگاه تعریف نشده است");

        _db.UserCompanies.Add(new UserCompany
        {
            UserId = userId,
            CompanyId = companyId,
            UnitId = unitId,
            RoleId = memberRoleId,
            IsActive = true,
            CreateDate = DateTime.Now
        });
        await _db.SaveChangesAsync();

        await _chat.OnMemberJoinedCompanyAsync(userId, companyId);
        return true;
    }

    public static string NormalizeMobile(string? mobile) =>
        LoginIdentifierNormalizer.Normalize(mobile);
}
