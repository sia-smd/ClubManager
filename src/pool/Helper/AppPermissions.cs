namespace pool.Helper;

/// <summary>
/// کدهای دسترسی سامانه. نگاشت نقش→دسترسی در دیتابیس (RolePermission) است.
/// </summary>
public static class AppPermissions
{
    public const string ClaimType = "Permission";

    // سوپر ادمین
    public const string ManageClubs = "system.manage_clubs";
    public const string ManageSubscriptionCatalog = "system.manage_subscription_catalog";
    public const string ManageBotRequests = "system.manage_bot_requests";

    // مدیریت باشگاه
    public const string ManageUsers = "club.manage_users";
    public const string ManageRoles = "club.manage_roles";
    public const string ManageUnits = "club.manage_units";
    public const string ManageDefinitions = "club.manage_definitions";
    public const string ManagePackages = "club.manage_packages";
    public const string ManageSubscription = "club.manage_subscription";
    public const string SendSms = "club.send_sms";
    public const string ViewIncomeReports = "club.view_income_reports";
    public const string ProvisionChat = "club.provision_chat";

    // عملیات پرسنل
    public const string RegisterIncome = "club.register_income";
    public const string ManageAttendance = "club.manage_attendance";
    public const string ManageClassStudents = "club.manage_class_students";
    public const string ViewStaffReports = "club.view_staff_reports";

    // عضو
    public const string ViewOwnClasses = "club.view_own_classes";
    public const string UseChat = "club.use_chat";
}
