using Microsoft.EntityFrameworkCore;
using pool.Models;

namespace pool.Helper;

public static class SuperAdminGuard
{
    public static async Task RemoveInvalidUserCompanyLinksAsync(PoolManagerContext db, ILogger? logger = null)
    {
        var superAdminRoleIds = await db.Roles.AsNoTracking()
            .Where(r => r.RoleName == AdminClaims.SuperAdminRoleName)
            .Select(r => r.Id)
            .ToListAsync();

        if (superAdminRoleIds.Count > 0)
        {
            var invalidByRole = await db.UserCompanies
                .Where(uc => superAdminRoleIds.Contains(uc.RoleId))
                .ToListAsync();
            if (invalidByRole.Count > 0)
            {
                db.UserCompanies.RemoveRange(invalidByRole);
                await db.SaveChangesAsync();
                logger?.LogInformation("Removed {Count} UserCompany rows with SuperAdmin role", invalidByRole.Count);
            }
        }

        var superAdminUserIds = await db.Users.AsNoTracking()
            .Where(u => u.IsSuperAdmin)
            .Select(u => u.Id)
            .ToListAsync();

        if (superAdminUserIds.Count == 0)
            return;

        var invalidByUser = await db.UserCompanies
            .Where(uc => superAdminUserIds.Contains(uc.UserId))
            .ToListAsync();

        if (invalidByUser.Count > 0)
        {
            db.UserCompanies.RemoveRange(invalidByUser);
            await db.SaveChangesAsync();
            logger?.LogInformation("Removed {Count} UserCompany rows for system super admins", invalidByUser.Count);
        }
    }

    public static Task<bool> IsSystemSuperAdminAsync(PoolManagerContext db, int userId) =>
        db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.IsSuperAdmin);
}
