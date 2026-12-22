using System.Security.Claims;

namespace pool.Helper;

public static class ClaimsPrincipalExtensions
{
    public const string CompanyIdClaimType = "CompanyId";
    public const string CompanyNameClaimType = "CompanyName";
    public const string UserIdClaimType = "UserId";
    public const string UserRoleClaimType = "UserRole";
    public const string UserRoleFarsiClaimType = "UserRoleFarsi";
    public const string DisplayNameClaimType = "DisplayName";

    public static int? GetUserId(this ClaimsPrincipal? user)
    {
        var value = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? user?.FindFirst(UserIdClaimType)?.Value;
        return int.TryParse(value, out var id) ? id : null;
    }

    public static int? GetCompanyId(this ClaimsPrincipal? user)
    {
        var value = user?.FindFirst(CompanyIdClaimType)?.Value;
        return int.TryParse(value, out var id) ? id : null;
    }

    public static string? GetCompanyName(this ClaimsPrincipal? user) =>
        user?.FindFirst(CompanyNameClaimType)?.Value;

    public static string? GetUserRole(this ClaimsPrincipal? user) =>
        user?.FindFirst(UserRoleClaimType)?.Value;

    public static string GetUserRoleFarsi(this ClaimsPrincipal? user)
    {
        var farsi = user?.FindFirst(UserRoleFarsiClaimType)?.Value;
        if (!string.IsNullOrWhiteSpace(farsi))
            return farsi.Trim();

        return RoleDisplayHelper.ToFarsiDisplay(user?.FindFirst(UserRoleClaimType)?.Value);
    }

    public static string? GetDisplayName(this ClaimsPrincipal? user) =>
        user?.FindFirst(DisplayNameClaimType)?.Value
        ?? user?.Identity?.Name;
}
