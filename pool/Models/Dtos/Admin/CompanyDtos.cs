namespace pool.Models.Dtos.Admin;

public class CompanyListItemDto
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public string? ChatChannelId { get; set; }
    public DateTime CreateDate { get; set; }
}

public class CompanyCreateDto
{
    public string CompanyName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public class CompanyUpdateDto : CompanyCreateDto
{
    public int Id { get; set; }
}

public class CompanyDeleteDto
{
    public int Id { get; set; }
}
