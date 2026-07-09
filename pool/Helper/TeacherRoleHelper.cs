namespace pool.Helper;

public static class TeacherRoleHelper
{
    public static bool IsTeacherRole(string? roleName, string? farsiName)
    {
        var normalizedRole = NormalizeRoleName(roleName);
        var normalizedFarsi = NormalizeRoleName(farsiName);

        return normalizedRole.Contains("teacher")
               || normalizedRole.Contains("coach")
               || normalizedRole.Contains("trainer")
               || normalizedFarsi.Contains("مربی")
               || normalizedFarsi.Contains("استاد")
               || normalizedFarsi.Contains("مدرس");
    }

    public static IReadOnlyList<int> GetTeacherRoleIds(IEnumerable<pool.Models.Role> roles) =>
        roles.Where(r => IsTeacherRole(r.RoleName, r.FarsiName))
            .Select(r => r.Id)
            .Distinct()
            .ToList();

    public static string NormalizeRoleName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return value.Trim()
            .Replace('\u200c', ' ')
            .Replace("ي", "ی")
            .Replace("ك", "ک")
            .ToLowerInvariant();
    }
}
