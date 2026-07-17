using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;

namespace pool.Services;

public class PermissionService
{
    private readonly PoolManagerContext _db;

    public PermissionService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<string>> GetPermissionCodesForRoleAsync(int? roleId, string? roleName)
    {
        if (AdminClaims.IsSuperAdminRole(roleName))
        {
            return await _db.Permissions.AsNoTracking()
                .Where(p => p.IsActive)
                .Select(p => p.Code)
                .ToListAsync();
        }

        if (roleId is null or <= 0)
            return [];

        return await _db.RolePermissions.AsNoTracking()
            .Where(rp => rp.RoleId == roleId.Value && rp.Permission.IsActive)
            .Select(rp => rp.Permission.Code)
            .Distinct()
            .ToListAsync();
    }
}
