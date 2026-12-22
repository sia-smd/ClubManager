namespace pool.Models.Dtos.Admin;

public class CompanyServiceDto
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int Price { get; set; }
    public int? Session { get; set; }
    public int? DurationDays { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    /// <summary>اگر حداقل یک نفر خریده و برنامه کلاس دارد، فقط نام و قیمت قابل ویرایش است.</summary>
    public bool IsStructureLocked { get; set; }
}

public class CompanyServiceCreateDto
{
    public string ServiceName { get; set; } = string.Empty;
    public int Price { get; set; }
    public int? Session { get; set; }
    public int? DurationDays { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public List<int>? DaysOfWeek { get; set; }
    public string? ClassStartTime { get; set; }
    public string? ClassEndTime { get; set; }
    public List<ClassTeacherAssignDto>? Teachers { get; set; }
}

public class CompanyServiceUpdateDto : CompanyServiceCreateDto
{
    public int Id { get; set; }
}

public class CompanyServiceIdDto
{
    public int CompanyServiceId { get; set; }
}

public class CompanyServiceDeleteDto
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
