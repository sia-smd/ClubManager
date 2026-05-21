using System.Security.Claims;

namespace pool.Helper
{

    public static class HttpContextAccessorExtensions
    {
        public static bool IsAuthenticated(this IHttpContextAccessor httpContextAccessor)
        {
            return httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated ?? false;
        }

        public static string GetUserName(this IHttpContextAccessor httpContextAccessor)
        {
            return httpContextAccessor.HttpContext?.User?.Identity?.Name;
        }

        public static string GetUserId(this IHttpContextAccessor httpContextAccessor)
        {
            return httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        public static bool IsInRole(this IHttpContextAccessor httpContextAccessor, string role)
        {
            return httpContextAccessor.HttpContext?.User?.IsInRole(role) ?? false;
        }

        public static bool HasClaim(this IHttpContextAccessor httpContextAccessor, string claimType, string claimValue = null)
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user == null) return false;

            return claimValue == null
                ? user.HasClaim(c => c.Type == claimType)
                : user.HasClaim(c => c.Type == claimType && c.Value == claimValue);
        }

        public static List<Claim> GetUserClaims(this IHttpContextAccessor httpContextAccessor)
        {
            return httpContextAccessor.HttpContext?.User?.Claims?.ToList() ?? new List<Claim>();
        }

        public static string GetUserRole(this IHttpContextAccessor httpContextAccessor)
        {
            return httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Role)?.Value;
        }
    }
}
