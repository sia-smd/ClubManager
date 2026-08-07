using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class ClassOverviewService
{
    private readonly PoolManagerContext _db;

    public ClassOverviewService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<List<ClassOverviewDto>> GetClassesAsync(int companyId)
    {
        var services = await _db.CompanyServices
            .AsNoTracking()
            .Include(s => s.ClassSchedule)!.ThenInclude(cs => cs.Days)
            .Include(s => s.ClassSchedule)!.ThenInclude(cs => cs.ClassTeachers).ThenInclude(t => t.User)
            .Include(s => s.UserCompanyServices)
            .Where(s => s.CompanyId == companyId
                        && s.IsActive == true
                        && ((s.Session ?? 0) > 0 || (s.DurationDays ?? 0) > 0))
            .OrderBy(s => s.ServiceName)
            .ToListAsync();

        return services.Select(MapClass).ToList();
    }

    public async Task<List<ClassStudentOverviewDto>> GetStudentsAsync(int companyServiceId, int companyId)
    {
        var exists = await _db.CompanyServices
            .AnyAsync(s => s.Id == companyServiceId && s.CompanyId == companyId);
        if (!exists)
            throw new InvalidOperationException("کلاس یافت نشد");

        var enrollments = await _db.UserCompanyServices
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.CompanyService)
            .Include(e => e.UserSessions)
            .Where(e => e.CompanyServiceId == companyServiceId)
            .ToListAsync();

        enrollments = enrollments
            .OrderBy(e => EnrollmentStatus.ListSortRank(e, e.CompanyService))
            .ThenByDescending(e => EnrollmentStatus.IsRemoved(e.StatusId)
                ? e.EndDate
                : (e.PurchaseDate ?? e.StartDate))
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
            .Select(e => MapStudent(
                e,
                creditByEnrollment.GetValueOrDefault(e.Id),
                paymentBalanceByEnrollment.GetValueOrDefault(e.Id)))
            .ToList();
    }

    public async Task<ClassStudentDetailDto> GetStudentDetailAsync(int userCompanyServiceId, int companyId)
    {
        var enrollment = await _db.UserCompanyServices
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.UserSessions).ThenInclude(s => s.MarkedByUser)
            .Include(e => e.CompanyService)
            .FirstOrDefaultAsync(e => e.Id == userCompanyServiceId
                                      && e.CompanyService.CompanyId == companyId)
            ?? throw new InvalidOperationException("ثبت‌نام یافت نشد");

        var credit = await _db.Credits
            .AsNoTracking()
            .Include(c => c.PaidType)
            .Include(c => c.Bank)
            .Include(c => c.DiscountSite)
            .Where(c => c.UserCompanyServiceId == userCompanyServiceId)
            .OrderByDescending(c => c.Id)
            .FirstOrDefaultAsync();

        var paymentBalance = await _db.UserPayments
            .AsNoTracking()
            .Where(p => p.UserCompanyServiceId == userCompanyServiceId)
            .SumAsync(p => (long?)p.Amount) ?? 0L;

        User? registeredBy = null;
        if (credit?.ByUserId is int byUserId)
        {
            registeredBy = await _db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == byUserId);
        }

        return new ClassStudentDetailDto
        {
            Student = MapStudent(enrollment, credit, paymentBalance),
            Payment = MapPayment(enrollment, credit, registeredBy, paymentBalance),
            Sessions = enrollment.UserSessions
                .OrderBy(s => s.SessionNumber)
                .Select(MapSession)
                .ToList()
        };
    }

    public async Task RemoveStudentAsync(int userCompanyServiceId, int companyId)
    {
        var enrollment = await _db.UserCompanyServices
            .Include(e => e.UserSessions)
            .Include(e => e.CompanyService)
            .FirstOrDefaultAsync(e => e.Id == userCompanyServiceId
                                      && e.CompanyService.CompanyId == companyId)
            ?? throw new InvalidOperationException("ثبت‌نام یافت نشد");

        if (EnrollmentStatus.IsRemoved(enrollment.StatusId))
            throw new InvalidOperationException("این شاگرد قبلاً از کلاس حذف شده است");

        enrollment.StatusId = EnrollmentStatus.Removed;
        enrollment.SessionsLeft = 0;
        enrollment.PaymentStatus = EnrollmentPaymentStatus.Cancelled;
        enrollment.EndDate = DateTime.Now;

        await _db.SaveChangesAsync();
    }

    private static ClassOverviewDto MapClass(CompanyService service)
    {
        var isOpenAccess = PackageTypeHelper.IsOpenAccess(service);
        var schedule = service.ClassSchedule;
        var dayValues = schedule?.Days
            .Select(d => d.DayOfWeek)
            .Distinct()
            .OrderBy(d => d)
            .ToList() ?? [];
        var dayNames = dayValues
            .Select(d => JalaliDateHelper.DayOfWeekFarsi((DayOfWeek)d))
            .ToList();

        var teachers = schedule?.ClassTeachers
            .Where(t => t.EndDate == null)
            .Select(t => ((t.User.FirstName ?? "") + " " + (t.User.LastName ?? "")).Trim())
            .Where(n => n.Length > 0)
            .ToList() ?? [];

        var enrollments = service.UserCompanyServices;
        return new ClassOverviewDto
        {
            CompanyServiceId = service.Id,
            ClassScheduleId = schedule?.Id,
            ServiceName = service.ServiceName,
            DaysLabel = isOpenAccess
                ? $"عضویت {service.DurationDays} روزه"
                : dayNames.Count > 0 ? string.Join("، ", dayNames) : "بدون برنامه",
            DaysOfWeek = isOpenAccess ? [] : dayValues,
            StartTime = isOpenAccess
                ? "دسترسی آزاد"
                : schedule is null ? "—" : schedule.StartTime.ToString(@"hh\:mm"),
            EndTime = isOpenAccess
                ? ""
                : schedule is null ? "—" : schedule.EndTime.ToString(@"hh\:mm"),
            Teachers = isOpenAccess
                ? "—"
                : teachers.Count > 0 ? string.Join("، ", teachers) : "—",
            PackageSessions = service.Session ?? 0,
            PackageDurationDays = service.DurationDays ?? 0,
            PackagePrice = service.Price,
            ActiveStudents = enrollments.Count(e => PackageTypeHelper.IsEnrollmentActive(e, service)),
            RemovedStudents = enrollments.Count(e => EnrollmentStatus.IsRemoved(e.StatusId)),
            TotalStudents = enrollments.Count,
            IsActive = service.IsActive == true,
            IsOpenAccess = isOpenAccess
        };
    }

    private static ClassStudentOverviewDto MapStudent(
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

        return new ClassStudentOverviewDto
        {
            UserCompanyServiceId = enrollment.Id,
            UserId = enrollment.UserId ?? 0,
            FullName = ((enrollment.User?.FirstName ?? "") + " " + (enrollment.User?.LastName ?? "")).Trim(),
            Mobile = enrollment.User?.Mobile,
            SessionsBuy = enrollment.SessionsBuy ?? 0,
            SessionsLeft = enrollment.SessionsLeft ?? 0,
            AttendedSessions = attended,
            IsOpenAccess = isOpenAccess,
            MembershipStart = FormatDate(DateOnly.FromDateTime(enrollment.StartDate)),
            MembershipEnd = FormatDate(DateOnly.FromDateTime(enrollment.EndDate)),
            Status = EnrollmentStatus.ToFarsiDisplay(enrollment.StatusId, isActive),
            FinalPrice = periodPrice,
            Discount = credit?.Discount ?? enrollment.Discount,
            PaidAmount = paidAmount,
            DebtAmount = debtAmount,
            IsDebtor = debtAmount > 0,
            PaidDate = FormatDate(credit?.PaidDate),
            PurchaseDate = enrollment.PurchaseDate?.ToString("yyyy-MM-dd"),
            CreditId = credit?.Id,
            PaidTypeName = credit?.PaidType?.PaidTypeName,
            BankName = credit?.Bank?.BankName,
            IsRemoved = EnrollmentStatus.IsRemoved(enrollment.StatusId),
            RemovedAt = EnrollmentStatus.IsRemoved(enrollment.StatusId)
                ? enrollment.EndDate.ToString("yyyy-MM-ddTHH:mm:ss")
                : null
        };
    }

    private static PaymentDetailDto? MapPayment(
        UserCompanyService enrollment,
        Credit? credit,
        User? registeredBy,
        long paymentBalance)
    {
        var periodPrice = enrollment.FinalPrice;
        var debtAmount = paymentBalance < 0 ? -paymentBalance : 0L;
        var paidAmount = periodPrice + paymentBalance;
        if (paidAmount < 0) paidAmount = 0;

        if (credit is null && paymentBalance == 0 && periodPrice == 0)
            return null;

        return new PaymentDetailDto
        {
            CreditId = credit?.Id ?? 0,
            FinalPrice = periodPrice,
            PriceAmount = credit?.PriceAmount ?? enrollment.Price,
            Discount = credit?.Discount ?? enrollment.Discount,
            PaidAmount = paidAmount,
            DebtAmount = debtAmount,
            IsDebtor = debtAmount > 0,
            PaidDate = FormatDate(credit?.PaidDate),
            PaidTypeName = credit?.PaidType?.PaidTypeName,
            BankName = credit?.Bank?.BankName,
            TransactionNumber = credit?.TransactionNumber,
            DiscountSiteName = credit?.DiscountSite?.SiteName,
            RegisteredByName = registeredBy is null
                ? null
                : ((registeredBy.FirstName ?? "") + " " + (registeredBy.LastName ?? "")).Trim()
        };
    }

    private static SessionAttendanceDto MapSession(UserSession session) => new()
    {
        SessionNumber = session.SessionNumber,
        ScheduledDate = FormatDate(session.ScheduledDate),
        StartTime = session.StartTime?.ToString(@"hh\:mm"),
        EndTime = session.EndTime?.ToString(@"hh\:mm"),
        IsAttended = session.IsAttended,
        AttendedAt = session.AttendedAt?.ToString("yyyy-MM-ddTHH:mm:ss"),
        MarkedByName = session.MarkedByUser is null
            ? null
            : ((session.MarkedByUser.FirstName ?? "") + " " + (session.MarkedByUser.LastName ?? "")).Trim()
    };

    private static string? FormatDate(DateOnly? date) =>
        date?.ToString("yyyy-MM-dd");
}
