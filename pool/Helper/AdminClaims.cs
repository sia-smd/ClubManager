using System.Security.Claims;

namespace pool.Helper;

public static class AdminClaims
{
    private static readonly string[] AdminRoleNames =
    {
        "Admin",
        "admin",
        "مدیر",
        "مدير"
    };

    public static bool IsAdmin(ClaimsPrincipal? user) =>
        IsAdminRole(user?.FindFirst("UserRole")?.Value);

    public static bool IsAdminRole(string? roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
            return false;

        return AdminRoleNames.Any(r =>
            roleName.Equals(r, StringComparison.OrdinalIgnoreCase));
    }
}
