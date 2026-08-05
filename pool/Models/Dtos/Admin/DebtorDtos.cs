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

public class DebtorSendSmsRequestDto
{
    public List<int> UserIds { get; set; } = [];
    /// <summary>custom | default</summary>
    public string Mode { get; set; } = "default";
    public string? CustomMessage { get; set; }
}

public class PersonalizedSmsItemDto
{
    public int UserId { get; set; }
    public string MessageBody { get; set; } = "";
}
