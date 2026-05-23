using System.Security.Claims;

namespace pool.Helper;

public static class HttpContextAccessorExtensions
{
    public static bool IsAuthenticated(this IHttpContextAccessor httpContextAccessor) =>
        httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

    public static string? GetUserName(this IHttpContextAccessor httpContextAccessor) =>
        httpContextAccessor.HttpContext?.User?.Identity?.Name;

    public static int? GetUserId(this IHttpContextAccessor httpContextAccessor) =>
        httpContextAccessor.HttpContext?.User.GetUserId();

    public static int? GetCompanyId(this IHttpContextAccessor httpContextAccessor) =>
        httpContextAccessor.HttpContext?.User.GetCompanyId();

    public static string? GetUserRole(this IHttpContextAccessor httpContextAccessor) =>
        httpContextAccessor.HttpContext?.User.GetUserRole();

    public static string? GetDisplayName(this IHttpContextAccessor httpContextAccessor) =>
        httpContextAccessor.HttpContext?.User.GetDisplayName();

    public static bool IsInRole(this IHttpContextAccessor httpContextAccessor, string role) =>
        httpContextAccessor.HttpContext?.User?.IsInRole(role) ?? false;

    public static bool HasClaim(this IHttpContextAccessor httpContextAccessor, string claimType, string? claimValue = null)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user is null) return false;

        return claimValue is null
            ? user.HasClaim(c => c.Type == claimType)
            : user.HasClaim(c => c.Type == claimType && c.Value == claimValue);
    }

    public static List<Claim> GetUserClaims(this IHttpContextAccessor httpContextAccessor) =>
        httpContextAccessor.HttpContext?.User?.Claims.ToList() ?? [];
}
