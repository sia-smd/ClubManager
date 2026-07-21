using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class MemberClassesService
{
    private readonly PoolManagerContext _db;
    private readonly ClassOverviewService _classOverview;

    public MemberClassesService(PoolManagerContext db, ClassOverviewService classOverview)
    {
        _db = db;
        _classOverview = classOverview;
    }

    public async Task<List<MyClassEnrollmentDto>> GetMyEnrollmentsAsync(int userId, int companyId)
    {
        var enrollments = await _db.UserCompanyServices
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.CompanyService)
                .ThenInclude(s => s!.ClassSchedule)!
                .ThenInclude(cs => cs.Days)
            .Include(e => e.CompanyService)
                .ThenInclude(s => s!.ClassSchedule)!
                .ThenInclude(cs => cs.ClassTeachers)
                .ThenInclude(t => t.User)
            .Include(e => e.UserSessions)
            .Where(e => e.UserId == userId && e.CompanyService.CompanyId == companyId)
            .ToListAsync();

        enrollments = enrollments
            .OrderBy(e => EnrollmentStatus.ListSortRank(e, e.CompanyService))
            .ThenByDescending(e => e.PurchaseDate ?? e.StartDate)
            .ThenByDescending(e => e.Id)
            .ToList();

        var enrollmentIds = enrollments.Select(e => e.Id).ToList();
        var credits = await _db.Credits
            .AsNoTracking()
            .Include(c => c.PaidType)
            .Include(c => c.Bank)
            .Where(c => c.UserCompanyServiceId != null && enrollmentIds.Contains(c.UserCompanyServiceId.Value))
            .ToListAsync();

        var creditByEnrollment = credits
            .GroupBy(c => c.UserCompanyServiceId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.Id).First());

        var paymentBalanceByEnrollment = await _db.UserPayments
            .AsNoTracking()
            .Where(p => enrollmentIds.Contains(p.UserCompanyServiceId))
            .GroupBy(p => p.UserCompanyServiceId)
            .Select(g => new { EnrollmentId = g.Key, Balance = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.EnrollmentId, x => x.Balance);

        return enrollments
            .Select(e => MapEnrollment(
                e,
                creditByEnrollment.GetValueOrDefault(e.Id),
                paymentBalanceByEnrollment.GetValueOrDefault(e.Id)))
            .ToList();
    }

    public async Task<ClassStudentDetailDto> GetMyEnrollmentDetailAsync(
        int userId, int userCompanyServiceId, int companyId)
    {
        var owns = await _db.UserCompanyServices.AnyAsync(e =>
            e.Id == userCompanyServiceId
            && e.UserId == userId
            && e.CompanyService.CompanyId == companyId);

        if (!owns)
            throw new InvalidOperationException("دسترسی به این کلاس مجاز نیست");

        return await _classOverview.GetStudentDetailAsync(userCompanyServiceId, companyId);
    }

    private static MyClassEnrollmentDto MapEnrollment(
        UserCompanyService enrollment,
        Credit? credit,
        long paymentBalance)
    {
        var service = enrollment.CompanyService;
        var isOpenAccess = PackageTypeHelper.IsOpenAccess(service);
        var isActive = PackageTypeHelper.IsEnrollmentActive(enrollment, service);
        var attended = enrollment.UserSessions.Count(s => s.IsAttended);
        var periodPrice = enrollment.FinalPrice;
        var debtAmount = paymentBalance < 0 ? -paymentBalance : 0L;
        var paidAmount = periodPrice + paymentBalance;
        if (paidAmount < 0) paidAmount = 0;

        var schedule = service.ClassSchedule;
        var dayNames = schedule?.Days
            .OrderBy(d => d.DayOfWeek)
            .Select(d => JalaliDateHelper.DayOfWeekFarsi((DayOfWeek)d.DayOfWeek))
            .ToList() ?? [];

        var teachers = schedule?.ClassTeachers
            .Where(t => t.EndDate == null)
            .Select(t => ((t.User.FirstName ?? "") + " " + (t.User.LastName ?? "")).Trim())
            .Where(n => n.Length > 0)
            .ToList() ?? [];

        return new MyClassEnrollmentDto
        {
            UserCompanyServiceId = enrollment.Id,
            ServiceName = service.ServiceName,
            DaysLabel = isOpenAccess
                ? $"عضویت {service.DurationDays} روزه"
                : dayNames.Count > 0 ? string.Join("، ", dayNames) : "—",
            StartTime = isOpenAccess
                ? "دسترسی آزاد"
                : schedule?.StartTime.ToString(@"hh\:mm") ?? "—",
            EndTime = isOpenAccess
                ? ""
                : schedule?.EndTime.ToString(@"hh\:mm") ?? "—",
            Teachers = teachers.Count > 0 ? string.Join("، ", teachers) : "—",
            SessionsBuy = enrollment.SessionsBuy ?? 0,
            SessionsLeft = enrollment.SessionsLeft ?? 0,
            AttendedSessions = attended,
            IsOpenAccess = isOpenAccess,
            MembershipStart = enrollment.StartDate.ToString("yyyy-MM-dd"),
            MembershipEnd = enrollment.EndDate.ToString("yyyy-MM-dd"),
            Status = EnrollmentStatus.ToFarsiDisplay(enrollment.StatusId, isActive),
            FinalPrice = periodPrice,
            PaidAmount = paidAmount,
            DebtAmount = debtAmount,
            IsDebtor = debtAmount > 0,
            PaidDate = credit?.PaidDate?.ToString("yyyy-MM-dd"),
            PaidTypeName = credit?.PaidType?.PaidTypeName,
            PurchaseDate = enrollment.PurchaseDate?.ToString("yyyy-MM-dd")
        };
    }
}
