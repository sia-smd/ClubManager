using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;

namespace pool.Services;

public static class InitialDatabaseSeeder
{
    public const string DefaultAdminMobile = "09937894484";
    public const string DefaultAdminPassword = "09937894484";
    public const string DefaultSuperAdminMobile = "09100000001";
    public const string DefaultSuperAdminPassword = "09100000001";
    public const string DefaultCompanyName = "باشگاه من";

    public static async Task ResetAndSeedAsync(PoolManagerContext db, ILogger? logger = null)
    {
        logger?.LogWarning("Resetting database and seeding initial data...");
        await ClearAllDataAsync(db, logger);
        await SeedAsync(db, logger);
        logger?.LogWarning(
            "Database reset complete. Admin login: {Mobile} / {Password}",
            DefaultAdminMobile,
            DefaultAdminPassword);
    }

    public static async Task SeedIfEmptyAsync(PoolManagerContext db, ILogger? logger = null)
    {
        if (await db.Companies.AnyAsync())
            return;

        logger?.LogInformation("No company found. Seeding initial data...");
        await SeedAsync(db, logger);
        logger?.LogInformation(
            "Initial seed complete. Admin: {AdminMobile} / {AdminPassword} | SuperAdmin: {SuperMobile} / {SuperPassword}",
            DefaultAdminMobile,
            DefaultAdminPassword,
            DefaultSuperAdminMobile,
            DefaultSuperAdminPassword);
    }

    public static async Task EnsureSystemRolesAndSuperAdminAsync(PoolManagerContext db, ILogger? logger = null)
    {
        if (!await db.Roles.AnyAsync(r => r.RoleName == AdminClaims.SuperAdminRoleName))
        {
            var nextRoleId = (await db.Roles.MaxAsync(r => (int?)r.Id) ?? 0) + 1;
            db.Roles.Add(new Role
            {
                Id = nextRoleId,
                RoleName = AdminClaims.SuperAdminRoleName,
                FarsiName = "سوپر ادمین",
                IsActive = true
            });
            await db.SaveChangesAsync();
            logger?.LogInformation("SuperAdmin role created with id={RoleId}", nextRoleId);
        }

        if (!await db.Roles.AnyAsync(r => r.RoleName == RoleNames.Admin))
        {
            var nextRoleId = (await db.Roles.MaxAsync(r => (int?)r.Id) ?? 0) + 1;
            db.Roles.Add(new Role
            {
                Id = nextRoleId,
                RoleName = RoleNames.Admin,
                FarsiName = "مدیر",
                IsActive = true
            });
            await db.SaveChangesAsync();
            logger?.LogInformation("Admin role created with id={RoleId}", nextRoleId);
        }

        var adminRoleId = await db.Roles
            .Where(r => r.RoleName == RoleNames.Admin)
            .Select(r => r.Id)
            .FirstAsync();

        var companyId = await db.Companies
            .Where(c => c.IsActive != false)
            .OrderBy(c => c.Id)
            .Select(c => c.Id)
            .FirstOrDefaultAsync();

        if (companyId <= 0)
            return;

        var unitId = await db.Units
            .Where(u => u.CompanyId == companyId && u.IsActive != false)
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .FirstOrDefaultAsync();

        if (unitId <= 0)
        {
            unitId = await UnitIdHelper.AllocateNextIdAsync(db);
            var unit = new Unit
            {
                Id = unitId,
                UnitName = UnitDefaults.PrimaryUnitName,
                CompanyId = companyId,
                IsActive = true
            };
            db.Units.Add(unit);
            await db.SaveChangesAsync();
        }

        await EnsureSuperAdminUserAsync(db, logger);

        await EnsureLinkedUserAsync(
            db,
            DefaultAdminMobile,
            DefaultAdminPassword,
            "مدیر",
            "سیستم",
            adminRoleId,
            companyId,
            unitId,
            logger,
            RoleNames.Admin);
    }

    private static async Task EnsureLinkedUserAsync(
        PoolManagerContext db,
        string mobile,
        string password,
        string firstName,
        string lastName,
        int roleId,
        int companyId,
        int unitId,
        ILogger? logger,
        string label)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Username == mobile || u.Mobile == mobile);

        if (user is null)
        {
            user = new User
            {
                FirstName = firstName,
                LastName = lastName,
                NationalId = mobile,
                Mobile = mobile,
                Username = mobile,
                Password = PasswordHasher.ToMd5HexUnicode(password),
                RealPass = password,
                IsActive = true,
                CreateDate = DateTime.Now
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            logger?.LogInformation("{Label} user created: {Mobile}", label, mobile);
        }

        var hasLink = await db.UserCompanies.AnyAsync(uc =>
            uc.UserId == user.Id && uc.RoleId == roleId && uc.IsActive);

        if (!hasLink)
        {
            db.UserCompanies.Add(new UserCompany
            {
                UserId = user.Id,
                CompanyId = companyId,
                UnitId = unitId,
                RoleId = roleId,
                IsActive = true,
                CreateDate = DateTime.Now
            });
            await db.SaveChangesAsync();
            logger?.LogInformation("{Label} user linked to company {CompanyId}", label, companyId);
        }
    }

    private static async Task ClearAllDataAsync(PoolManagerContext db, ILogger? logger)
    {
        await db.Database.ExecuteSqlRawAsync("""
            IF OBJECT_ID(N'dbo.UserSession', N'U') IS NOT NULL DELETE FROM dbo.UserSession;
            IF OBJECT_ID(N'dbo.ClassTeacher', N'U') IS NOT NULL DELETE FROM dbo.ClassTeacher;
            IF OBJECT_ID(N'dbo.ClassScheduleDay', N'U') IS NOT NULL DELETE FROM dbo.ClassScheduleDay;
            IF OBJECT_ID(N'dbo.ClassSchedule', N'U') IS NOT NULL DELETE FROM dbo.ClassSchedule;
            IF OBJECT_ID(N'dbo.CreditDetail', N'U') IS NOT NULL DELETE FROM dbo.CreditDetail;
            IF OBJECT_ID(N'dbo.Credit', N'U') IS NOT NULL DELETE FROM dbo.Credit;
            IF OBJECT_ID(N'dbo.UserPayment', N'U') IS NOT NULL DELETE FROM dbo.UserPayment;
            IF OBJECT_ID(N'dbo.UserCompanyServices', N'U') IS NOT NULL DELETE FROM dbo.UserCompanyServices;
            IF OBJECT_ID(N'dbo.UserCompany', N'U') IS NOT NULL DELETE FROM dbo.UserCompany;
            IF OBJECT_ID(N'dbo.RolePermission', N'U') IS NOT NULL DELETE FROM dbo.RolePermission;
            IF OBJECT_ID(N'dbo.Permission', N'U') IS NOT NULL DELETE FROM dbo.Permission;
            IF OBJECT_ID(N'dbo.BuffetItems', N'U') IS NOT NULL DELETE FROM dbo.BuffetItems;
            IF OBJECT_ID(N'dbo.CompanyServices', N'U') IS NOT NULL DELETE FROM dbo.CompanyServices;
            IF OBJECT_ID(N'dbo.Bank', N'U') IS NOT NULL DELETE FROM dbo.Bank;
            IF OBJECT_ID(N'dbo.DiscountSites', N'U') IS NOT NULL DELETE FROM dbo.DiscountSites;
            IF OBJECT_ID(N'dbo.Units', N'U') IS NOT NULL DELETE FROM dbo.Units;
            IF OBJECT_ID(N'dbo.Messages', N'U') IS NOT NULL DELETE FROM dbo.Messages;
            IF OBJECT_ID(N'dbo.Chart', N'U') IS NOT NULL DELETE FROM dbo.Chart;
            IF OBJECT_ID(N'dbo.PaidType', N'U') IS NOT NULL DELETE FROM dbo.PaidType;
            IF OBJECT_ID(N'dbo.TypeService', N'U') IS NOT NULL DELETE FROM dbo.TypeService;
            IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DELETE FROM dbo.Users;
            IF OBJECT_ID(N'dbo.Company', N'U') IS NOT NULL DELETE FROM dbo.Company;
            IF OBJECT_ID(N'dbo.Roles', N'U') IS NOT NULL DELETE FROM dbo.Roles;
            """);

        if (await TableExistsAsync(db, "Company"))
            await db.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('dbo.Company', RESEED, 0)");

        if (await TableExistsAsync(db, "Users"))
            await db.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('dbo.Users', RESEED, 0)");

        if (await TableExistsAsync(db, "UserCompany"))
            await db.Database.ExecuteSqlRawAsync("DBCC CHECKIDENT ('dbo.UserCompany', RESEED, 0)");

        logger?.LogInformation("All application data cleared.");
    }

    private static async Task SeedAsync(PoolManagerContext db, ILogger? logger)
    {
        const int companyId = 1;
        const int adminRoleId = 1;
        const int superAdminRoleId = 5;
        const int unitId = 1;

        var company = new Company
        {
            Id = companyId,
            CompanyName = DefaultCompanyName,
            Description = "شرکت پیش‌فرض سیستم",
            IsActive = true,
            CreateDate = DateTime.Now,
            MemberShip = 0
        };

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            SET IDENTITY_INSERT dbo.Company ON;
            INSERT INTO dbo.Company (Id, CompanyName, Description, IsActive, CreateDate, MemberShip)
            VALUES ({companyId}, {company.CompanyName}, {company.Description}, 1, GETDATE(), 0);
            SET IDENTITY_INSERT dbo.Company OFF;
            """);

        var roles = new[]
        {
            new Role { Id = 1, RoleName = RoleNames.Admin, FarsiName = "مدیر", IsActive = true },
            new Role { Id = 2, RoleName = RoleNames.Member, FarsiName = "عضو", IsActive = true },
            new Role { Id = 3, RoleName = RoleNames.Coach, FarsiName = "مربی", IsActive = true },
            new Role { Id = 4, RoleName = RoleNames.Staff, FarsiName = "پرسنل", IsActive = true },
            new Role { Id = superAdminRoleId, RoleName = AdminClaims.SuperAdminRoleName, FarsiName = "سوپر ادمین", IsActive = true }
        };
        db.Roles.AddRange(roles);

        db.Units.Add(new Unit
        {
            Id = unitId,
            UnitName = UnitDefaults.PrimaryUnitName,
            CompanyId = companyId,
            IsActive = true
        });

        var passwordHash = PasswordHasher.ToMd5HexUnicode(DefaultAdminPassword);
        var adminUser = new User
        {
            FirstName = "مدیر",
            LastName = "سیستم",
            NationalId = "0937894484",
            Mobile = DefaultAdminMobile,
            Username = DefaultAdminMobile,
            Password = passwordHash,
            RealPass = DefaultAdminPassword,
            IsActive = true,
            CreateDate = DateTime.Now
        };
        db.Users.Add(adminUser);
        await db.SaveChangesAsync();

        db.UserCompanies.Add(new UserCompany
        {
            UserId = adminUser.Id,
            CompanyId = companyId,
            UnitId = unitId,
            RoleId = adminRoleId,
            IsActive = true,
            CreateDate = DateTime.Now
        });

        var superAdminUser = new User
        {
            FirstName = "سوپر",
            LastName = "ادمین",
            NationalId = DefaultSuperAdminMobile,
            Mobile = DefaultSuperAdminMobile,
            Username = DefaultSuperAdminMobile,
            Password = PasswordHasher.ToMd5HexUnicode(DefaultSuperAdminPassword),
            RealPass = DefaultSuperAdminPassword,
            IsActive = true,
            IsSuperAdmin = true,
            CreateDate = DateTime.Now
        };
        db.Users.Add(superAdminUser);

        await db.SaveChangesAsync();
        logger?.LogInformation("Seeded company, roles, unit, admin user (super admin is system-only, no UserCompany).");
    }

    private static async Task EnsureSuperAdminUserAsync(PoolManagerContext db, ILogger? logger = null)
    {
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Username == DefaultSuperAdminMobile || u.Mobile == DefaultSuperAdminMobile);

        if (user is null)
        {
            user = new User
            {
                FirstName = "سوپر",
                LastName = "ادمین",
                NationalId = DefaultSuperAdminMobile,
                Mobile = DefaultSuperAdminMobile,
                Username = DefaultSuperAdminMobile,
                Password = PasswordHasher.ToMd5HexUnicode(DefaultSuperAdminPassword),
                RealPass = DefaultSuperAdminPassword,
                IsActive = true,
                IsSuperAdmin = true,
                CreateDate = DateTime.Now
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            logger?.LogInformation("SuperAdmin user created: {Mobile}", DefaultSuperAdminMobile);
        }
        else if (!user.IsSuperAdmin)
        {
            user.IsSuperAdmin = true;
            await db.SaveChangesAsync();
            logger?.LogInformation("Marked existing user {Mobile} as system SuperAdmin", DefaultSuperAdminMobile);
        }

        await SuperAdminGuard.RemoveInvalidUserCompanyLinksAsync(db, logger);
    }

    private static async Task<bool> TableExistsAsync(PoolManagerContext db, string tableName)
    {
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT CASE WHEN OBJECT_ID(@table, 'U') IS NOT NULL THEN 1 ELSE 0 END
                """;
            var parameter = command.CreateParameter();
            parameter.ParameterName = "@table";
            parameter.Value = $"dbo.{tableName}";
            command.Parameters.Add(parameter);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result) == 1;
        }
        finally
        {
            await connection.CloseAsync();
        }
    }
}
