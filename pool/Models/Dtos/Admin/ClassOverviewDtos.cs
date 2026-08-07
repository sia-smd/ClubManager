namespace pool.Models.Dtos.Admin;

public class ClassOverviewDto
{
    public int CompanyServiceId { get; set; }
    public int? ClassScheduleId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string DaysLabel { get; set; } = string.Empty;
    /// <summary>DayOfWeek values (0=Sunday … 6=Saturday) for timetable placement.</summary>
    public List<int> DaysOfWeek { get; set; } = [];
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Teachers { get; set; } = string.Empty;
    public int PackageSessions { get; set; }
    public long PackagePrice { get; set; }
    public int ActiveStudents { get; set; }
    public int RemovedStudents { get; set; }
    public int TotalStudents { get; set; }
    public bool IsActive { get; set; }
    public bool IsOpenAccess { get; set; }
    public int PackageDurationDays { get; set; }
}

public class ClassStudentOverviewDto
{
    public int UserCompanyServiceId { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public int SessionsBuy { get; set; }
    public int SessionsLeft { get; set; }
    public int AttendedSessions { get; set; }
    public string Status { get; set; } = string.Empty;
    public long FinalPrice { get; set; }
    public long? Discount { get; set; }
    /// <summary>مبلغی که تا الان برای این دوره پرداخت شده.</summary>
    public long PaidAmount { get; set; }
    /// <summary>بدهی باقی‌مانده این دوره (ریال). صفر یعنی بدهکار نیست.</summary>
    public long DebtAmount { get; set; }
    public bool IsDebtor { get; set; }
    public string? PaidDate { get; set; }
    public string? PurchaseDate { get; set; }
    public long? CreditId { get; set; }
    public string? PaidTypeName { get; set; }
    public string? BankName { get; set; }
    public bool IsRemoved { get; set; }
    public string? RemovedAt { get; set; }
    public bool IsOpenAccess { get; set; }
    public string? MembershipStart { get; set; }
    public string? MembershipEnd { get; set; }
}

public class ClassOverviewRequestDto
{
    public int CompanyServiceId { get; set; }
}

public class ClassStudentDetailRequestDto
{
    public int UserCompanyServiceId { get; set; }
}

public class ClassStudentRemoveRequestDto
{
    public int UserCompanyServiceId { get; set; }
}

public class ClassStudentDetailDto
{
    public ClassStudentOverviewDto Student { get; set; } = new();
    public PaymentDetailDto? Payment { get; set; }
    public List<SessionAttendanceDto> Sessions { get; set; } = [];
}

public class SessionAttendanceDto
{
    public int SessionNumber { get; set; }
    public string? ScheduledDate { get; set; }
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
    public bool IsAttended { get; set; }
    public string? AttendedAt { get; set; }
    public string? MarkedByName { get; set; }
}

public class PaymentDetailDto
{
    public long CreditId { get; set; }
    public long FinalPrice { get; set; }
    public long? PriceAmount { get; set; }
    public long? Discount { get; set; }
    public long PaidAmount { get; set; }
    public long DebtAmount { get; set; }
    public bool IsDebtor { get; set; }
    public string? PaidDate { get; set; }
    public string? PaidTypeName { get; set; }
    public string? BankName { get; set; }
    public string? TransactionNumber { get; set; }
    public string? DiscountSiteName { get; set; }
    public string? RegisteredByName { get; set; }
}
