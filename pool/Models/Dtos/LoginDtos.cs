namespace pool.Models.Dtos;

public class LoginCompanyOptionDto
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? RoleName { get; set; }
    public string? RoleFarsiName { get; set; }
}

public class SelectCompanyRequestDto
{
    public int CompanyId { get; set; }
}
