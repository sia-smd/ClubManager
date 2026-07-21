namespace pool.Models.Dtos.Admin;

public class MyClassEnrollmentDto
{
    public int UserCompanyServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string DaysLabel { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Teachers { get; set; } = string.Empty;
    public int SessionsBuy { get; set; }
    public int SessionsLeft { get; set; }
    public int AttendedSessions { get; set; }
    public bool IsOpenAccess { get; set; }
    public string Status { get; set; } = string.Empty;
    public long FinalPrice { get; set; }
    public long PaidAmount { get; set; }
    public long DebtAmount { get; set; }
    public bool IsDebtor { get; set; }
    public string? PaidDate { get; set; }
    public string? PurchaseDate { get; set; }
    public string? PaidTypeName { get; set; }
    public string? MembershipStart { get; set; }
    public string? MembershipEnd { get; set; }
}

public class MyClassDetailRequestDto
{
    public int UserCompanyServiceId { get; set; }
}
