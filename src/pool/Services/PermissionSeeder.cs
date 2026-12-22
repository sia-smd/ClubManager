using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;

namespace pool.Services;

public static class PermissionSeeder
{
    private static readonly (string Code, string Title)[] Catalog =
    [
        (AppPermissions.ManageClubs, "مدیریت باشگاه‌ها"),
        (AppPermissions.ManageSubscriptionCatalog, "کاتالوگ اشتراک"),
        (AppPermissions.ManageBotRequests, "درخواست ربات اختصاصی"),
        (AppPermissions.ManageUsers, "مدیریت کاربران"),
        (AppPermissions.ManageRoles, "مدیریت نقش‌ها"),
        (AppPermissions.ManageUnits, "واحدهای سازمانی"),
        (AppPermissions.ManageDefinitions, "تعاریف پایه"),
        (AppPermissions.ManagePackages, "پکیج‌ها"),
        (AppPermissions.ManageSubscription, "اشتراک باشگاه"),
        (AppPermissions.SendSms, "ارسال پیامک"),
        (AppPermissions.ViewIncomeReports, "گزارش درآمد"),
        (AppPermissions.ProvisionChat, "راه‌اندازی چت"),
        (AppPermissions.RegisterIncome, "ثبت درآمد"),
        (AppPermissions.ManageAttendance, "حضور و غیاب"),
        (AppPermissions.ManageClassStudents, "کلاس‌ها و شاگردان"),
        (AppPermissions.ViewStaffReports, "گزارشات پرسنل"),
        (AppPermissions.ViewOwnClasses, "کلاس‌های من"),
        (AppPermissions.UseChat, "پیام‌ها")
    ];

    private static readonly string[] AdminPermissions =
    [
        AppPermissions.ManageUsers,
        AppPermissions.ManageRoles,
        AppPermissions.ManageUnits,
        AppPermissions.ManageDefinitions,
        AppPermissions.ManagePackages,
        AppPermissions.ManageSubscription,
        AppPermissions.SendSms,
        AppPermissions.ViewIncomeReports,
        AppPermissions.ProvisionChat,
        AppPermissions.RegisterIncome,
        AppPermissions.ManageAttendance,
        AppPermissions.ManageClassStudents,
        AppPermissions.ViewStaffReports,
        AppPermissions.ViewOwnClasses,
        AppPermissions.UseChat
    ];

    private static readonly string[] StaffPermissions =
    [
        AppPermissions.RegisterIncome,
        AppPermissions.ManageAttendance,
        AppPermissions.ManageClassStudents,
        AppPermissions.ViewStaffReports,
        AppPermissions.ViewOwnClasses,
        AppPermissions.UseChat
    ];

    private static readonly string[] MemberPermissions =
    [
        AppPermissions.ViewOwnClasses,
        AppPermissions.UseChat
    ];

    private static readonly string[] SuperAdminPermissions =
    [
        AppPermissions.ManageClubs,
        AppPermissions.ManageSubscriptionCatalog,
        AppPermissions.ManageBotRequests,
        ..AdminPermissions
    ];

    public static async Task EnsureSeededAsync(PoolManagerContext db, ILogger? logger = null)
    {
        foreach (var (code, title) in Catalog)
        {
            var existing = await db.Permissions.FirstOrDefaultAsync(p => p.Code == code);
            if (existing is null)
            {
                db.Permissions.Add(new Permission { Code = code, Title = title, IsActive = true });
            }
            else if (existing.Title != title || !existing.IsActive)
            {
                existing.Title = title;
                existing.IsActive = true;
            }
        }

        await db.SaveChangesAsync();

        var permissions = await db.Permissions.AsNoTracking().ToDictionaryAsync(p => p.Code, p => p.Id);
        var roles = await db.Roles.AsNoTracking().ToListAsync();

        foreach (var role in roles)
        {
            var codes = ResolveCodesForRole(role.RoleName);
            if (codes.Length == 0)
                continue;

            foreach (var code in codes)
            {
                if (!permissions.TryGetValue(code, out var permissionId))
                    continue;

                var exists = await db.RolePermissions.AnyAsync(rp =>
                    rp.RoleId == role.Id && rp.PermissionId == permissionId);
                if (exists)
                    continue;

                db.RolePermissions.Add(new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permissionId
                });
            }
        }

        await db.SaveChangesAsync();
        logger?.LogInformation("Permission catalog and role mappings ensured.");
    }

    private static string[] ResolveCodesForRole(string? roleName)
    {
        if (AdminClaims.IsSuperAdminRole(roleName))
            return SuperAdminPermissions;
        if (AdminClaims.IsAdminRole(roleName))
            return AdminPermissions;
        if (RoleAccessHelper.IsMemberRole(roleName))
            return MemberPermissions;
        // Coach / Staff / other club operational roles
        return StaffPermissions;
    }
}
