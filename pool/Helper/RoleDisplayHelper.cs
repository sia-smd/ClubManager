namespace pool.Helper;

public static class RoleDisplayHelper
{
    public static string ToFarsiDisplay(string? roleName, string? farsiName = null)
    {
        if (!string.IsNullOrWhiteSpace(farsiName))
            return farsiName.Trim();

        return (roleName ?? "").Trim().ToLowerInvariant() switch
        {
            "admin" => "مدیر",
            "coach" => "مربی",
            "teacher" => "استاد",
            "trainer" => "مربی",
            "member" => "عضو",
            "staff" => "پرسنل",
            "superadmin" => "سوپر ادمین",
            _ => string.IsNullOrWhiteSpace(roleName) ? "کاربر" : roleName.Trim()
        };
    }
}
