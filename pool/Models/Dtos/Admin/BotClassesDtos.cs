namespace pool.Models.Dtos.Admin;

public class BotMyClassesStatusDto
{
    public bool Found { get; set; }
    public int? UserId { get; set; }
    public string? FullName { get; set; }
    public List<BotMyClassItemDto> Classes { get; set; } = [];
    public string Message { get; set; } = "";
}

public class BotMyClassItemDto
{
    public int UserCompanyServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public string DaysLabel { get; set; } = "";
    public string StartTime { get; set; } = "";
    public string EndTime { get; set; } = "";
    public string Teachers { get; set; } = "";
    public int SessionsBuy { get; set; }
    public int SessionsLeft { get; set; }
    public int AttendedSessions { get; set; }
    public bool IsOpenAccess { get; set; }
    public bool IsToday { get; set; }
    public string Status { get; set; } = "";
    public long FinalPrice { get; set; }
    public long DebtAmount { get; set; }
    public string? MembershipStartJalali { get; set; }
    public string? MembershipEndJalali { get; set; }
}

public class BotAvailableClassesStatusDto
{
    public bool Found { get; set; }
    public List<BotAvailableClassItemDto> Classes { get; set; } = [];
    public string Message { get; set; } = "";
}

public class BotAvailableClassItemDto
{
    public int CompanyServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public string DaysLabel { get; set; } = "";
    public string StartTime { get; set; } = "";
    public string EndTime { get; set; } = "";
    public string Teachers { get; set; } = "";
    public int PackageSessions { get; set; }
    public int SessionsRemaining { get; set; }
    public int PackageDurationDays { get; set; }
    public long PackagePrice { get; set; }
    public bool IsOpenAccess { get; set; }
    public string? StartDateJalali { get; set; }
    public string? EndDateJalali { get; set; }
    public string? Description { get; set; }
}
