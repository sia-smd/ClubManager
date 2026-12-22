using pool.Models;

namespace pool.Helper;

public static class PackageTypeHelper
{
    public static bool IsSessionBased(CompanyService service) =>
        (service.Session ?? 0) > 0;

    public static bool IsOpenAccess(CompanyService service) =>
        (service.Session ?? 0) == 0 && (service.DurationDays ?? 0) > 0;

    public static bool IsEnrollmentActive(UserCompanyService enrollment, CompanyService service)
    {
        if (enrollment.StatusId != EnrollmentStatus.Active)
            return false;

        if (IsSessionBased(service))
            return (enrollment.SessionsLeft ?? 0) > 0;

        if (IsOpenAccess(service))
            return enrollment.EndDate.Date >= DateTime.Today;

        return false;
    }
}
