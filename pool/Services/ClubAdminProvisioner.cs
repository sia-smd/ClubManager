using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;

namespace pool.Services;

public sealed class ClubAdminProvisionResult
{
    public int UserId { get; init; }
    public int CompanyId { get; init; }
    public int RoleId { get; init; }
    public bool UserCreated { get; init; }
    public bool PasswordUpdated { get; init; }
    public bool MembershipCreated { get; init; }
    public bool MembershipReactivated { get; init; }
}

public static class ClubAdminProvisioner
{
    public static async Task<ClubAdminProvisionResult> EnsureClubAdminAsync(
        PoolManagerContext db,
        string mobile,
        string password,
        ILogger? logger = null)
    {
        var loginId = LoginIdentifierNormalizer.Normalize(mobile);
        if (!LoginIdentifierNormalizer.IsValidMobile(loginId))
            throw new InvalidOperationException("شماره موبایل معتبر نیست");

        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("رمز عبور الزامی است");

        await InitialDatabaseSeeder.EnsureSystemRolesAndSuperAdminAsync(db, logger);

        var adminRoleId = await db.Roles
            .Where(r => r.RoleName == "Admin")
            .Select(r => r.Id)
            .FirstAsync();

        var companyId = await db.Companies
            .Where(c => c.IsActive != false)
            .OrderBy(c => c.Id)
            .Select(c => c.Id)
            .FirstOrDefaultAsync();

        if (companyId <= 0)
            throw new InvalidOperationException("هیچ شرکت فعالی در دیتابیس وجود ندارد");

        var unitId = await db.Units
            .Where(u => u.CompanyId == companyId && u.IsActive != false)
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .FirstOrDefaultAsync();

        if (unitId <= 0)
        {
            var unit = new Unit
            {
                UnitName = "واحد اصلی",
                CompanyId = companyId,
                IsActive = true
            };
            db.Units.Add(unit);
            await db.SaveChangesAsync();
            unitId = unit.Id;
            logger?.LogInformation("Default unit created for company {CompanyId}", companyId);
        }

        var users = await db.Users.ToListAsync();
        var user = users.FirstOrDefault(u =>
        {
            var username = LoginIdentifierNormalizer.Normalize(u.Username);
            var nationalId = LoginIdentifierNormalizer.Normalize(u.NationalId);
            var userMobile = LoginIdentifierNormalizer.Normalize(u.Mobile);

            return LoginIdentifierNormalizer.AreEquivalent(username, loginId)
                   || LoginIdentifierNormalizer.AreEquivalent(nationalId, loginId)
                   || LoginIdentifierNormalizer.AreEquivalent(userMobile, loginId);
        });

        var userCreated = false;
        var passwordUpdated = false;

        if (user is null)
        {
            user = new User
            {
                FirstName = "مدیر",
                LastName = "باشگاه",
                NationalId = loginId,
                Mobile = loginId,
                Username = loginId,
                Password = PasswordHasher.ToMd5HexUnicode(password),
                RealPass = password,
                IsActive = true,
                CreateDate = DateTime.Now
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            userCreated = true;
            logger?.LogInformation("Club admin user created: {Mobile}", loginId);
        }
        else
        {
            user.Mobile = loginId;
            user.Username = loginId;
            if (string.IsNullOrWhiteSpace(user.NationalId))
                user.NationalId = loginId;
            user.Password = PasswordHasher.ToMd5HexUnicode(password);
            user.RealPass = password;
            user.IsActive = true;
            await db.SaveChangesAsync();
            passwordUpdated = true;
            logger?.LogInformation("Club admin user updated: Id={UserId}", user.Id);
        }

        var membership = await db.UserCompanies
            .FirstOrDefaultAsync(uc =>
                uc.UserId == user.Id &&
                uc.CompanyId == companyId &&
                uc.RoleId == adminRoleId);

        var membershipCreated = false;
        var membershipReactivated = false;

        if (membership is null)
        {
            db.UserCompanies.Add(new UserCompany
            {
                UserId = user.Id,
                CompanyId = companyId,
                UnitId = unitId,
                RoleId = adminRoleId,
                IsActive = true,
                CreateDate = DateTime.Now
            });
            await db.SaveChangesAsync();
            membershipCreated = true;
            logger?.LogInformation(
                "Club admin linked to company {CompanyId} with Admin role {RoleId}",
                companyId,
                adminRoleId);
        }
        else if (!membership.IsActive)
        {
            membership.IsActive = true;
            membership.UnitId = unitId;
            await db.SaveChangesAsync();
            membershipReactivated = true;
            logger?.LogInformation("Club admin membership reactivated for company {CompanyId}", companyId);
        }

        return new ClubAdminProvisionResult
        {
            UserId = user.Id,
            CompanyId = companyId,
            RoleId = adminRoleId,
            UserCreated = userCreated,
            PasswordUpdated = passwordUpdated,
            MembershipCreated = membershipCreated,
            MembershipReactivated = membershipReactivated
        };
    }
}
