namespace pool.Models.Dtos.Admin;

public class CompanyServiceDto
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int Price { get; set; }
    public int? Session { get; set; }
    public int? DurationDays { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public class CompanyServiceCreateDto
{
    public string ServiceName { get; set; } = string.Empty;
    public int Price { get; set; }
    public int? Session { get; set; }
    public int? DurationDays { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public class CompanyServiceUpdateDto : CompanyServiceCreateDto
{
    public int Id { get; set; }
}

public class CompanyServiceOptionDto
{
    public int Id { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int Price { get; set; }
    public int? Session { get; set; }
    public int? DurationDays { get; set; }
}
