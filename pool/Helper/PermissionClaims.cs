using System.Security.Claims;

namespace pool.Helper;

public static class PermissionClaims
{
    public static bool HasPermission(this ClaimsPrincipal? user, string permission)
    {
        if (user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(permission))
            return false;

        return user.HasClaim(AppPermissions.ClaimType, permission);
    }

    public static bool HasAnyPermission(this ClaimsPrincipal? user, params string[] permissions) =>
        permissions.Any(user.HasPermission);

    /// <summary>کاربری که فقط دسترسی عضو دارد (بدون عملیات پرسنل/مدیر).</summary>
    public static bool IsMemberOnly(this ClaimsPrincipal? user)
    {
        if (user?.Identity?.IsAuthenticated != true)
            return false;

        if (AdminClaims.IsSuperAdmin(user))
            return false;

        return !user.HasAnyPermission(
            AppPermissions.RegisterIncome,
            AppPermissions.ManageAttendance,
            AppPermissions.ManageClassStudents,
            AppPermissions.ViewStaffReports,
            AppPermissions.ManageUsers,
            AppPermissions.ManageDefinitions,
            AppPermissions.ManagePackages,
            AppPermissions.ManageSubscription,
            AppPermissions.ViewIncomeReports);
    }
}
