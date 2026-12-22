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
    public bool HasPendingDebtPayment { get; set; }
    public long? PendingDebtAmount { get; set; }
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

public class PayDebtResultDto
{
    public long RequestId { get; set; }
    public long PaidAmount { get; set; }
    public long RemainingDebt { get; set; }
    public string Status { get; set; } = "Pending";
}

public class DebtPaymentRequestListItemDto
{
    public long Id { get; set; }
    public int UserId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public int UserCompanyServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public long Amount { get; set; }
    /// <summary>بدهی عضو در لحظه ثبت درخواست.</summary>
    public long DebtAtSubmit { get; set; }
    public string ReceiptImagePath { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string StatusFarsi { get; set; } = string.Empty;
    public string? CreateDate { get; set; }
    public string? ReviewedAt { get; set; }
    public string? ReviewedByName { get; set; }
    public string? ReviewNote { get; set; }
}

public class DebtPaymentReviewRequestDto
{
    public long RequestId { get; set; }
    public string? ReviewNote { get; set; }
}

public class DebtPaymentListFilterDto
{
    public string? Status { get; set; }
    /// <summary>جستجو در نام یا شماره موبایل عضو.</summary>
    public string? MemberSearch { get; set; }
    public int? CompanyServiceId { get; set; }
}

public class DebtPaymentListResultDto
{
    public List<DebtPaymentRequestListItemDto> Items { get; set; } = [];
    public List<LookupItemDto> Classes { get; set; } = [];
}

public class MyDebtPaymentListItemDto
{
    public long Id { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public long Amount { get; set; }
    public long DebtAtSubmit { get; set; }
    public string ReceiptImagePath { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string StatusFarsi { get; set; } = string.Empty;
    public string? CreateDate { get; set; }
    public string? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
}
