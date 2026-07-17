using System.Security.Claims;

namespace pool.Helper;

public static class AdminClaims
{
    public const string SuperAdminRoleName = "SuperAdmin";

    private static readonly string[] AdminRoleNames =
    {
        RoleNames.Admin,
        "admin",
        "مدیر",
        "مدير"
    };

    private static readonly string[] SuperAdminRoleNames =
    {
        SuperAdminRoleName,
        "superadmin",
        "سوپر ادمین",
        "سوپرادمین"
    };

    public static bool IsAdmin(ClaimsPrincipal? user) =>
        IsAdminRole(user?.FindFirst("UserRole")?.Value);

    public static bool IsSuperAdmin(ClaimsPrincipal? user) =>
        IsSuperAdminRole(user?.FindFirst("UserRole")?.Value);

    public static bool IsAdminRole(string? roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
            return false;

        return AdminRoleNames.Any(r =>
            roleName.Equals(r, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsSuperAdminRole(string? roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
            return false;

        return SuperAdminRoleNames.Any(r =>
            roleName.Equals(r, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Roles a club admin may assign to members — never SuperAdmin.</summary>
    public static bool IsClubAssignableRole(string? roleName) =>
        !IsSuperAdminRole(roleName);
}
