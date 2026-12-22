namespace pool.Helper;

public static class RoleDisplayHelper
{
    public static string ToFarsiDisplay(string? roleName, string? farsiName = null)
    {
        if (!string.IsNullOrWhiteSpace(farsiName))
            return farsiName.Trim();

        return (roleName ?? "").Trim().ToLowerInvariant() switch
        {
            var r when string.Equals(r, RoleNames.Admin, StringComparison.OrdinalIgnoreCase) => "مدیر",
            var r when string.Equals(r, RoleNames.Coach, StringComparison.OrdinalIgnoreCase) => "مربی",
            "teacher" => "استاد",
            "trainer" => "مربی",
            var r when string.Equals(r, RoleNames.Member, StringComparison.OrdinalIgnoreCase) => "عضو",
            var r when string.Equals(r, RoleNames.Staff, StringComparison.OrdinalIgnoreCase) => "پرسنل",
            var r when string.Equals(r, AdminClaims.SuperAdminRoleName, StringComparison.OrdinalIgnoreCase) => "سوپر ادمین",
            _ => string.IsNullOrWhiteSpace(roleName) ? "کاربر" : roleName.Trim()
        };
    }
}
