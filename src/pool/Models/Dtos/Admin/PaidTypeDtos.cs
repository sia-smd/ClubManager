namespace pool.Models.Dtos.Admin;

public class PaidTypeDto
{
    public int Id { get; set; }
    public string PaidTypeName { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public bool IsActive { get; set; }
}

public class PaidTypeCreateDto
{
    public string PaidTypeName { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public bool IsActive { get; set; } = true;
}

public class PaidTypeUpdateDto : PaidTypeCreateDto
{
    public int Id { get; set; }
}

public class PaidTypeDeleteDto
{
    public int Id { get; set; }
}
