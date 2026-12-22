using pool.Models;

namespace pool.Helper;

/// <summary>
/// مقادیر StatusId در UserCompanyService.
/// </summary>
public static class EnrollmentStatus
{
    public const int Active = 1;
    public const int Completed = 2;
    public const int Removed = 3;

    public static bool IsRemoved(int statusId) => statusId == Removed;

    public static bool IsActiveRecord(int statusId) => statusId == Active;

    /// <summary>
    /// ترتیب نمایش لیست: فعال → پایان‌یافته → حذف‌شده
    /// </summary>
    public static int ListSortRank(UserCompanyService enrollment, CompanyService service)
    {
        if (IsRemoved(enrollment.StatusId))
            return 2;

        return PackageTypeHelper.IsEnrollmentActive(enrollment, service) ? 0 : 1;
    }

    public static string ToFarsiDisplay(int statusId, bool isActiveEnrollment) =>
        statusId switch
        {
            Removed => "حذف‌شده",
            _ when isActiveEnrollment => "فعال",
            _ => "پایان‌یافته"
        };
}
