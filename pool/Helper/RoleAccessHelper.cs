using System.Security.Claims;

namespace pool.Helper;

public static class RoleAccessHelper
{
    /// <summary>Club member (عضو) — not admin, coach, or staff.</summary>
    public static bool IsOrdinaryMember(ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return false;

        if (AdminClaims.IsAdmin(user) || AdminClaims.IsSuperAdmin(user))
            return false;

        return IsMemberRole(user.FindFirst("UserRole")?.Value);
    }

    public static bool IsMemberRole(string? roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
            return false;

        if (TeacherRoleHelper.IsTeacherRole(roleName, null))
            return false;

        var normalized = TeacherRoleHelper.NormalizeRoleName(roleName);
        return normalized is "member" or "عضو";
    }

    /// <summary>Coach, staff, or admin — anyone who is not an ordinary member or super admin.</summary>
    public static bool IsClubStaff(ClaimsPrincipal? user) =>
        user?.Identity?.IsAuthenticated == true
        && !AdminClaims.IsSuperAdmin(user)
        && !IsOrdinaryMember(user);
}
