using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class UserService
{
    private readonly PoolManagerContext _db;
    private readonly ChatIntegrationService _chat;

    public UserService(PoolManagerContext db, ChatIntegrationService chat)
    {
        _db = db;
        _chat = chat;
    }

    public async Task<bool> NationalIdExistsAsync(string nationalId) =>
        await IdentifierExistsAsync(nationalId, mobile: null);

    public async Task<bool> MobileExistsAsync(string mobile) =>
        await IdentifierExistsAsync(nationalId: null, mobile: mobile);

    public async Task<bool> IdentifierExistsAsync(string? nationalId, string? mobile, int? excludeUserId = null)
    {
        var users = await _db.Users.AsNoTracking().ToListAsync();
        return UserIdentityMatcher.FindByIdentifiers(users, nationalId, mobile, excludeUserId) is not null;
    }

    public async Task<UserLookupResultDto> LookupForClubAsync(
        string? nationalId,
        string? mobile,
        int companyId,
        int? excludeUserId = null)
    {
        var normalizedMobile = LoginIdentifierNormalizer.Normalize(mobile);
        var normalizedNationalId = LoginIdentifierNormalizer.Normalize(nationalId);

        var mobileArg = string.IsNullOrWhiteSpace(normalizedMobile) ? null : normalizedMobile;
        var nationalIdArg = string.IsNullOrWhiteSpace(normalizedNationalId) ? null : normalizedNationalId;

        if (mobileArg is null && (nationalIdArg is null || nationalIdArg.Length < 8))
            return new UserLookupResultDto();

        var user = await FindUserByIdentifiersAsync(nationalIdArg, mobileArg, excludeUserId);
        if (user is null)
            return new UserLookupResultDto();

        if (user.IsSuperAdmin)
        {
            return new UserLookupResultDto
            {
                Found = true,
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Mobile = user.Mobile,
                NationalId = user.NationalId,
                IsSystemSuperAdmin = true
            };
        }

        var link = await _db.UserCompanies.AsNoTracking()
            .Include(uc => uc.Role)
            .FirstOrDefaultAsync(uc => uc.UserId == user.Id && uc.CompanyId == companyId);

        return new UserLookupResultDto
        {
            Found = true,
            UserId = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Mobile = user.Mobile,
            NationalId = user.NationalId,
            AlreadyInCompany = link is not null && link.IsActive,
            ClubRoleId = link?.RoleId,
            ClubRoleName = link?.Role?.FarsiName ?? link?.Role?.RoleName
        };
    }

    private async Task<User?> FindUserByIdentifiersAsync(string? nationalId, string? mobile, int? excludeUserId = null)
    {
        var users = await _db.Users.ToListAsync();
        return UserIdentityMatcher.FindByIdentifiers(users, nationalId, mobile, excludeUserId);
    }

    private static void EnsureIdentifiersDoNotConflict(IReadOnlyList<User> users, string? nationalId, string? mobile, int? excludeUserId = null)
    {
        User? byNational = null;
        User? byMobile = null;

        foreach (var user in users)
        {
            if (excludeUserId is int id && user.Id == id)
                continue;

            if (!string.IsNullOrWhiteSpace(nationalId) &&
                (LoginIdentifierNormalizer.AreEquivalent(user.NationalId, nationalId) ||
                 LoginIdentifierNormalizer.AreEquivalent(user.Username, nationalId)))
                byNational = user;

            if (!string.IsNullOrWhiteSpace(mobile) &&
                (LoginIdentifierNormalizer.AreEquivalent(user.Mobile, mobile) ||
                 LoginIdentifierNormalizer.AreEquivalent(user.Username, mobile) ||
                 LoginIdentifierNormalizer.AreEquivalent(user.NationalId, mobile)))
                byMobile = user;
        }

        if (byNational is not null && byMobile is not null && byNational.Id != byMobile.Id)
            throw new InvalidOperationException("کد ملی و شماره موبایل متعلق به دو کاربر متفاوت هستند.");
    }

    public async Task<List<UserListItemDto>> GetListAsync(int companyId)
    {
        return await _db.UserCompanies
            .Where(uc => uc.CompanyId == companyId && !uc.User.IsSuperAdmin)
            .OrderByDescending(uc => uc.CreateDate)
            .Select(uc => new UserListItemDto
            {
                Id = uc.User.Id,
                RoleId = uc.RoleId,
                FirstName = uc.User.FirstName,
                LastName = uc.User.LastName,
                Username = uc.User.Username,
                Mobile = uc.User.Mobile,
                NationalId = uc.User.NationalId,
                RoleName = uc.Role.RoleName,
                RoleFarsiName = uc.Role.FarsiName,
                IsActive = uc.IsActive && (uc.User.IsActive ?? false)
            })
            .ToListAsync();
    }

    public async Task<List<SmsRecipientDto>> GetSmsRecipientsAsync(int companyId) =>
        await _db.UserCompanies.AsNoTracking()
            .Where(uc => uc.CompanyId == companyId && uc.IsActive && uc.User.IsActive != false)
            .Where(uc => uc.User.Mobile != null && uc.User.Mobile != "")
            .OrderBy(uc => uc.User.FirstName)
            .ThenBy(uc => uc.User.LastName)
            .Select(uc => new SmsRecipientDto
            {
                UserId = uc.UserId,
                FullName = ((uc.User.FirstName ?? "") + " " + (uc.User.LastName ?? "")).Trim(),
                Mobile = uc.User.Mobile,
                RoleName = uc.Role.FarsiName ?? uc.Role.RoleName ?? ""
            })
            .ToListAsync();

    public async Task<List<SmsRecipientDto>> SearchSmsRecipientsAsync(int companyId, string? query, int limit = 12)
    {
        limit = Math.Clamp(limit <= 0 ? 12 : limit, 1, 30);
        var q = (query ?? "").Trim();
        if (q.Length < 2)
            return [];

        var digits = new string(q.Where(char.IsDigit).ToArray());

        var baseQuery = _db.UserCompanies.AsNoTracking()
            .Where(uc => uc.CompanyId == companyId && uc.IsActive && uc.User.IsActive != false)
            .Where(uc => uc.User.Mobile != null && uc.User.Mobile != "");

        if (digits.Length >= 3)
        {
            baseQuery = baseQuery.Where(uc =>
                (uc.User.Mobile != null && uc.User.Mobile.Contains(digits))
                || (uc.User.FirstName != null && uc.User.FirstName.Contains(q))
                || (uc.User.LastName != null && uc.User.LastName.Contains(q))
                || ((uc.User.FirstName ?? "") + " " + (uc.User.LastName ?? "")).Contains(q));
        }
        else
        {
            baseQuery = baseQuery.Where(uc =>
                (uc.User.FirstName != null && uc.User.FirstName.Contains(q))
                || (uc.User.LastName != null && uc.User.LastName.Contains(q))
                || ((uc.User.FirstName ?? "") + " " + (uc.User.LastName ?? "")).Contains(q)
                || (uc.User.Mobile != null && uc.User.Mobile.Contains(q)));
        }

        return await baseQuery
            .OrderBy(uc => uc.User.FirstName)
            .ThenBy(uc => uc.User.LastName)
            .Take(limit)
            .Select(uc => new SmsRecipientDto
            {
                UserId = uc.UserId,
                FullName = ((uc.User.FirstName ?? "") + " " + (uc.User.LastName ?? "")).Trim(),
                Mobile = uc.User.Mobile,
                RoleName = uc.Role.FarsiName ?? uc.Role.RoleName ?? ""
            })
            .ToListAsync();
    }

    public async Task<List<SmsClassOptionDto>> GetSmsClassesAsync(int companyId)
    {
        var services = await _db.CompanyServices
            .AsNoTracking()
            .Include(s => s.UserCompanyServices)
            .Where(s => s.CompanyId == companyId
                        && s.IsActive == true
                        && ((s.Session ?? 0) > 0 || (s.DurationDays ?? 0) > 0))
            .OrderBy(s => s.ServiceName)
            .ToListAsync();

        return services.Select(s =>
        {
            var activeCount = s.UserCompanyServices?
                .Count(e => !EnrollmentStatus.IsRemoved(e.StatusId)
                            && PackageTypeHelper.IsEnrollmentActive(e, s))
                ?? 0;

            return new SmsClassOptionDto
            {
                CompanyServiceId = s.Id,
                ServiceName = s.ServiceName ?? "",
                IsOpenAccess = PackageTypeHelper.IsOpenAccess(s),
                ActiveStudentCount = activeCount
            };
        }).ToList();
    }

    public async Task<List<SmsRecipientDto>> GetClassSmsRecipientsAsync(int companyId, int companyServiceId)
    {
        var service = await _db.CompanyServices
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == companyServiceId && s.CompanyId == companyId)
            ?? throw new InvalidOperationException("کلاس یافت نشد");

        var enrollments = await _db.UserCompanyServices
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.CompanyService)
            .Where(e => e.CompanyServiceId == companyServiceId)
            .Where(e => e.StatusId != EnrollmentStatus.Removed)
            .ToListAsync();

        return enrollments
            .Where(e => e.UserId is > 0)
            .Where(e => PackageTypeHelper.IsEnrollmentActive(e, e.CompanyService ?? service))
            .Where(e => e.User != null && !string.IsNullOrWhiteSpace(e.User.Mobile))
            .GroupBy(e => e.UserId!.Value)
            .Select(g =>
            {
                var e = g.First();
                var name = ((e.User!.FirstName ?? "") + " " + (e.User.LastName ?? "")).Trim();
                return new SmsRecipientDto
                {
                    UserId = e.UserId!.Value,
                    FullName = string.IsNullOrWhiteSpace(name) ? "بدون نام" : name,
                    Mobile = e.User.Mobile,
                    RoleName = "شاگرد"
                };
            })
            .OrderBy(x => x.FullName)
            .ToList();
    }

    public async Task<List<RoleOptionDto>> GetRolesAsync() =>
        await _db.Roles
            .Where(r => r.IsActive != false && r.RoleName != AdminClaims.SuperAdminRoleName)
            .OrderBy(r => r.Id)
            .Select(r => new RoleOptionDto
            {
                Id = r.Id,
                RoleName = r.RoleName,
                FarsiName = r.FarsiName
            })
            .ToListAsync();

    private async Task EnsureClubAssignableRoleAsync(int roleId)
    {
        var role = await _db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == roleId);
        if (role is null || !AdminClaims.IsClubAssignableRole(role.RoleName))
            throw new InvalidOperationException("نقش انتخاب‌شده برای باشگاه مجاز نیست");
    }

    public async Task<UserCreateResultDto> CreateAsync(UserCreateDto dto, int companyId)
    {
        var nationalId = LoginIdentifierNormalizer.Normalize(dto.NationalId);
        var mobile = LoginIdentifierNormalizer.Normalize(dto.Mobile);

        if (string.IsNullOrWhiteSpace(mobile))
            throw new InvalidOperationException("شماره موبایل الزامی است");

        if (!LoginIdentifierNormalizer.IsValidMobile(mobile))
            throw new InvalidOperationException("شماره موبایل نامعتبر است");

        if (string.IsNullOrWhiteSpace(nationalId))
            nationalId = mobile;

        var username = nationalId;

        if (!await _db.Roles.AnyAsync(r => r.Id == dto.RoleId))
            throw new InvalidOperationException("نقش انتخاب‌شده معتبر نیست");

        await EnsureClubAssignableRoleAsync(dto.RoleId);

        await EnsureCompanyForMembershipAsync(companyId);

        var unitId = await _db.Units
            .Where(u => u.CompanyId == companyId && (u.IsActive == null || u.IsActive == true))
            .OrderBy(u => u.Id)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync();

        if (unitId is null)
            throw new InvalidOperationException("واحد سازمانی برای این شرکت تعریف نشده است");

        var allUsers = await _db.Users.ToListAsync();
        EnsureIdentifiersDoNotConflict(allUsers, nationalId, mobile);

        var existingUser = UserIdentityMatcher.FindByIdentifiers(allUsers, nationalId, mobile);

        if (existingUser?.IsSuperAdmin == true)
            throw new InvalidOperationException("این حساب سوپرادمین سیستم است و نمی‌توان آن را به باشگاه اضافه کرد");

        var nationalIdAlreadyInSystem = existingUser is not null;

        if (existingUser is not null)
        {
            var existingLink = await _db.UserCompanies
                .Include(uc => uc.Role)
                .FirstOrDefaultAsync(uc => uc.UserId == existingUser.Id && uc.CompanyId == companyId);

            if (existingLink is not null)
            {
                if (!existingLink.IsActive)
                {
                    existingLink.IsActive = true;
                    existingLink.RoleId = dto.RoleId;
                    existingLink.UnitId = unitId.Value;

                    if (!string.IsNullOrWhiteSpace(dto.Password))
                    {
                        existingUser.Password = PasswordHasher.ToMd5HexUnicode(dto.Password);
                        existingUser.RealPass = dto.Password;
                    }

                    existingUser.IsActive = true;
                    await _db.SaveChangesAsync();

                    await _chat.OnStaffJoinedCompanyAsync(existingUser.Id, companyId);

                    var reactivatedRole = await _db.Roles.FindAsync(dto.RoleId);
                    return new UserCreateResultDto
                    {
                        Id = existingUser.Id,
                        RoleId = dto.RoleId,
                        FirstName = existingUser.FirstName,
                        LastName = existingUser.LastName,
                        Username = existingUser.Username,
                        Mobile = existingUser.Mobile,
                        NationalId = existingUser.NationalId,
                        RoleName = reactivatedRole?.RoleName,
                        RoleFarsiName = reactivatedRole?.FarsiName,
                        IsActive = true,
                        NationalIdAlreadyInSystem = true,
                        AddedToCompany = true,
                        AlreadyInCompany = false
                    };
                }

                return new UserCreateResultDto
                {
                    Id = existingUser.Id,
                    RoleId = existingLink.RoleId,
                    FirstName = existingUser.FirstName,
                    LastName = existingUser.LastName,
                    Username = existingUser.Username,
                    Mobile = existingUser.Mobile,
                    NationalId = existingUser.NationalId,
                    RoleName = existingLink.Role?.RoleName,
                    RoleFarsiName = existingLink.Role?.FarsiName,
                    IsActive = existingLink.IsActive && (existingUser.IsActive ?? false),
                    NationalIdAlreadyInSystem = true,
                    AddedToCompany = false,
                    AlreadyInCompany = true
                };
            }

            var userCompany = new UserCompany
            {
                UserId = existingUser.Id,
                CompanyId = companyId,
                UnitId = unitId.Value,
                RoleId = dto.RoleId,
                IsActive = true,
                CreateDate = DateTime.Now
            };

            _db.UserCompanies.Add(userCompany);
            await _db.SaveChangesAsync();

            await _chat.OnStaffJoinedCompanyAsync(existingUser.Id, companyId);

            var role = await _db.Roles.FindAsync(dto.RoleId);

            return new UserCreateResultDto
            {
                Id = existingUser.Id,
                RoleId = dto.RoleId,
                FirstName = existingUser.FirstName,
                LastName = existingUser.LastName,
                Username = existingUser.Username,
                Mobile = existingUser.Mobile,
                NationalId = existingUser.NationalId,
                RoleName = role?.RoleName,
                RoleFarsiName = role?.FarsiName,
                IsActive = true,
                NationalIdAlreadyInSystem = true,
                AddedToCompany = true,
                AlreadyInCompany = false
            };
        }

        if (await IdentifierExistsAsync(nationalId, mobile))
            throw new InvalidOperationException("این کد ملی یا شماره موبایل قبلاً ثبت شده است");

        var passwordHash = PasswordHasher.ToMd5HexUnicode(dto.Password);

        var user = new User
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            NationalId = nationalId,
            Mobile = mobile,
            Username = username,
            Password = passwordHash,
            RealPass = dto.Password,
            IsActive = true,
            CreateDate = DateTime.Now
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        _db.UserCompanies.Add(new UserCompany
        {
            UserId = user.Id,
            CompanyId = companyId,
            UnitId = unitId.Value,
            RoleId = dto.RoleId,
            IsActive = true,
            CreateDate = DateTime.Now
        });
        await _db.SaveChangesAsync();

        await _chat.OnStaffJoinedCompanyAsync(user.Id, companyId);

        var newRole = await _db.Roles.FindAsync(dto.RoleId);

        return new UserCreateResultDto
        {
            Id = user.Id,
            RoleId = dto.RoleId,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Username = user.Username,
            Mobile = user.Mobile,
            NationalId = user.NationalId,
            RoleName = newRole?.RoleName,
            RoleFarsiName = newRole?.FarsiName,
            IsActive = true,
            NationalIdAlreadyInSystem = false,
            AddedToCompany = true,
            AlreadyInCompany = false
        };
    }

    public async Task<UserListItemDto> UpdateAsync(UserUpdateDto dto, int companyId)
    {
        if (dto.UserId <= 0)
            throw new InvalidOperationException("کاربر نامعتبر است");

        var nationalId = LoginIdentifierNormalizer.Normalize(dto.NationalId);
        var mobile = LoginIdentifierNormalizer.Normalize(dto.Mobile);

        if (string.IsNullOrWhiteSpace(nationalId))
            throw new InvalidOperationException("کد ملی الزامی است");

        if (string.IsNullOrWhiteSpace(mobile))
            throw new InvalidOperationException("شماره موبایل الزامی است");

        if (!LoginIdentifierNormalizer.IsValidMobile(mobile))
            throw new InvalidOperationException("شماره موبایل نامعتبر است");

        if (!await _db.Roles.AnyAsync(r => r.Id == dto.RoleId))
            throw new InvalidOperationException("نقش انتخاب‌شده معتبر نیست");

        await EnsureClubAssignableRoleAsync(dto.RoleId);

        var link = await _db.UserCompanies
            .Include(uc => uc.User)
            .Include(uc => uc.Role)
            .FirstOrDefaultAsync(uc => uc.CompanyId == companyId && uc.UserId == dto.UserId);

        if (link is null || link.User is null)
            throw new InvalidOperationException("کاربر یافت نشد");

        var allUsers = await _db.Users.ToListAsync();
        EnsureIdentifiersDoNotConflict(allUsers, nationalId, mobile, dto.UserId);

        if (UserIdentityMatcher.FindByIdentifiers(allUsers, nationalId, mobile, dto.UserId) is not null)
            throw new InvalidOperationException("این کد ملی یا شماره موبایل قبلاً ثبت شده است");

        var user = link.User;
        user.FirstName = dto.FirstName.Trim();
        user.LastName = dto.LastName.Trim();
        user.Mobile = mobile;
        user.NationalId = nationalId;
        user.Username = nationalId;

        if (!string.IsNullOrWhiteSpace(dto.Password))
        {
            user.Password = PasswordHasher.ToMd5HexUnicode(dto.Password);
            user.RealPass = dto.Password;
        }

        link.RoleId = dto.RoleId;
        link.IsActive = true;
        user.IsActive = true;

        await _db.SaveChangesAsync();

        var role = await _db.Roles.FindAsync(dto.RoleId);
        return new UserListItemDto
        {
            Id = user.Id,
            RoleId = dto.RoleId,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Username = user.Username,
            Mobile = user.Mobile,
            NationalId = user.NationalId,
            RoleName = role?.RoleName,
            RoleFarsiName = role?.FarsiName,
            IsActive = true
        };
    }

    public async Task DeleteAsync(int userId, int companyId)
    {
        if (userId <= 0)
            throw new InvalidOperationException("کاربر نامعتبر است");

        var link = await _db.UserCompanies
            .Include(uc => uc.User)
            .FirstOrDefaultAsync(uc => uc.CompanyId == companyId && uc.UserId == userId);

        if (link is null)
            throw new InvalidOperationException("کاربر یافت نشد");

        link.IsActive = false;

        var hasAnyActiveLink = await _db.UserCompanies
            .AnyAsync(uc => uc.UserId == userId && uc.Id != link.Id && uc.IsActive);

        if (!hasAnyActiveLink && link.User is not null)
        {
            link.User.IsActive = false;
        }

        await _db.SaveChangesAsync();
    }

    public async Task SetActiveAsync(int userId, int companyId, bool isActive)
    {
        if (userId <= 0)
            throw new InvalidOperationException("کاربر نامعتبر است");

        var link = await _db.UserCompanies
            .Include(uc => uc.User)
            .FirstOrDefaultAsync(uc => uc.CompanyId == companyId && uc.UserId == userId)
            ?? throw new InvalidOperationException("کاربر یافت نشد");

        link.IsActive = isActive;
        if (link.User is not null)
            link.User.IsActive = isActive;

        await _db.SaveChangesAsync();
    }

    private async Task EnsureCompanyForMembershipAsync(int companyId)
    {
        var company = await _db.Companies.FindAsync(companyId);
        if (company is null)
            throw new InvalidOperationException("شرکت شما در سیستم یافت نشد. لطفاً با پشتیبانی تماس بگیرید.");

        if (company.IsActive == false)
            throw new InvalidOperationException("شرکت شما غیرفعال است. امکان افزودن کاربر وجود ندارد.");
    }
}
