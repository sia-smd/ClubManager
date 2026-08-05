namespace pool.Models.Dtos.Admin;

public class DebtorPackageDebtDto
{
    public int UserCompanyServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public long DebtAmount { get; set; }
}

public class DebtorListItemDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string? Mobile { get; set; }
    public long TotalDebt { get; set; }
    public string PackagesSummary { get; set; } = "";
    public List<DebtorPackageDebtDto> Packages { get; set; } = [];
}

public class BotDebtStatusDto
{
    public bool Found { get; set; }
    public int? UserId { get; set; }
    public string? FullName { get; set; }
    public long TotalDebt { get; set; }
    public string PackagesSummary { get; set; } = "";
    public List<DebtorPackageDebtDto> Packages { get; set; } = [];
    public string Message { get; set; } = "";
}

public class DebtorSendSmsRequestDto
{
    public List<int> UserIds { get; set; } = [];
    /// <summary>custom | default</summary>
    public string Mode { get; set; } = "default";
    public string? CustomMessage { get; set; }
    public bool ChannelSms { get; set; } = true;
    public bool ChannelBale { get; set; }
    public List<Guid>? BotIds { get; set; }
}

public class PersonalizedSmsItemDto
{
    public int UserId { get; set; }
    public string MessageBody { get; set; } = "";
}
