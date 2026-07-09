namespace pool.Models.Dtos.Admin;

public class BankDto
{
    public int Id { get; set; }
    public string BankName { get; set; } = string.Empty;
    public int? CompanyId { get; set; }
    public string? ApiKey { get; set; }
    public string? SecurityCode { get; set; }
    public string? Username { get; set; }
    public bool IsActive { get; set; }
}

public class BankCreateDto
{
    public string BankName { get; set; } = string.Empty;
    public string? ApiKey { get; set; }
    public string? SecurityCode { get; set; }
    public string? Username { get; set; }
    public bool IsActive { get; set; } = true;
}

public class BankUpdateDto : BankCreateDto
{
    public int Id { get; set; }
}

public class BankDeleteDto
{
    public int Id { get; set; }
}
