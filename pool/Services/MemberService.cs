using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class MemberService
{
    private readonly PoolManagerContext _db;

    public MemberService(PoolManagerContext db)
    {
        _db = db;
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

        await EnsureOrdinaryMemberAsync(user.Id, companyId);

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

        var password = normalized.Length >= 4 ? normalized[^4..] : "1234";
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

        await EnsureOrdinaryMemberAsync(user.Id, companyId);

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
            await EnsureOrdinaryMemberAsync(id, companyId);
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

    private async Task EnsureOrdinaryMemberAsync(int userId, int companyId)
    {
        var exists = await _db.UserOridinaryCompanies
            .AnyAsync(x => x.UserId == userId && x.CompanyId == companyId);
        if (exists) return;

        _db.UserOridinaryCompanies.Add(new UserOridinaryCompany
        {
            UserId = userId,
            CompanyId = companyId,
            IsActive = true
        });
        await _db.SaveChangesAsync();
    }

    public static string NormalizeMobile(string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile)) return "";
        var digits = new string(mobile.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("98") && digits.Length == 12)
            digits = "0" + digits[2..];
        if (digits.Length == 10 && digits.StartsWith('9'))
            digits = "0" + digits;
        return digits;
    }
}
