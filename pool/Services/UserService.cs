using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class UserService
{
    private readonly PoolManagerContext _db;

    public UserService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<bool> NationalIdExistsAsync(string nationalId)
    {
        var trimmed = nationalId.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return false;

        return await _db.Users.AnyAsync(u => u.NationalId == trimmed || u.Username == trimmed);
    }

    public async Task<List<UserListItemDto>> GetListAsync(int companyId)
    {
        return await _db.UserCompanies
            .Where(uc => uc.CompanyId == companyId)
            .OrderByDescending(uc => uc.CreateDate)
            .Select(uc => new UserListItemDto
            {
                Id = uc.User.Id,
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

    public async Task<List<RoleOptionDto>> GetRolesAsync() =>
        await _db.Roles
            .OrderBy(r => r.Id)
            .Select(r => new RoleOptionDto
            {
                Id = r.Id,
                RoleName = r.RoleName,
                FarsiName = r.FarsiName
            })
            .ToListAsync();

    public async Task<UserCreateResultDto> CreateAsync(UserCreateDto dto, int companyId)
    {
        var nationalId = dto.NationalId.Trim();
        var username = nationalId;

        if (string.IsNullOrWhiteSpace(username))
            username = dto.Mobile.Trim();

        if (!await _db.Roles.AnyAsync(r => r.Id == dto.RoleId))
            throw new InvalidOperationException("نقش انتخاب‌شده معتبر نیست");

        var unitId = await _db.Units
            .Where(u => u.CompanyId == companyId && (u.IsActive == null || u.IsActive == true))
            .OrderBy(u => u.Id)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync();

        if (unitId is null)
            throw new InvalidOperationException("واحد سازمانی برای این شرکت تعریف نشده است");

        var existingUser = await _db.Users
            .FirstOrDefaultAsync(u =>
                (!string.IsNullOrWhiteSpace(nationalId) && u.NationalId == nationalId)
                || u.Username == username);

        var nationalIdAlreadyInSystem = existingUser is not null;

        if (existingUser is not null)
        {
            var existingLink = await _db.UserCompanies
                .Include(uc => uc.Role)
                .FirstOrDefaultAsync(uc => uc.UserId == existingUser.Id && uc.CompanyId == companyId);

            if (existingLink is not null)
            {
                return new UserCreateResultDto
                {
                    Id = existingUser.Id,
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

            var role = await _db.Roles.FindAsync(dto.RoleId);

            return new UserCreateResultDto
            {
                Id = existingUser.Id,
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

        if (await _db.Users.AnyAsync(u => u.Username == username))
            throw new InvalidOperationException("این نام کاربری قبلاً ثبت شده است");

        var passwordHash = PasswordHasher.ToMd5HexUnicode(dto.Password);

        var user = new User
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            NationalId = nationalId,
            Mobile = dto.Mobile.Trim(),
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

        var newRole = await _db.Roles.FindAsync(dto.RoleId);

        return new UserCreateResultDto
        {
            Id = user.Id,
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
}
