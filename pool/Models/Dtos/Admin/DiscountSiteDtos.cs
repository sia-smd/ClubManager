namespace pool.Models.Dtos.Admin;

public class DiscountSiteDto
{
    public int Id { get; set; }
    public string? SiteName { get; set; }
    public int? CompanyId { get; set; }
    public decimal? DiscountPercent { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; }
}

public class DiscountSiteCreateDto
{
    public string SiteName { get; set; } = string.Empty;
    public decimal? DiscountPercent { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; } = true;
}

public class DiscountSiteUpdateDto : DiscountSiteCreateDto
{
    public int Id { get; set; }
}
