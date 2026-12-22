using System.Text.Json.Serialization;

namespace pool.Models.Dtos.Admin;

public class CompanyListItemDto
{
    public int Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
    public List<string> Domains { get; set; } = [];
    public bool IsActive { get; set; }
    public string? ChatChannelId { get; set; }
    public decimal DailyDeductionRate { get; set; }
    public DateTime CreateDate { get; set; }

    public bool HasAdmin { get; set; }
    public string? AdminMobile { get; set; }
    public string? AdminName { get; set; }
    public int UserCount { get; set; }
    public decimal TotalSales { get; set; }
    public decimal MembershipBalance { get; set; }
}

public class CompanyCreateDto
{
    public string CompanyName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? Description { get; set; }
    public List<string> Domains { get; set; } = [];
    public bool IsActive { get; set; } = true;
    public decimal DailyDeductionRate { get; set; }

    /// <summary>شماره موبایل مدیر باشگاه — باید یکتا باشد و هر شماره فقط به یک باشگاه تعلق دارد.</summary>
    [JsonPropertyName("adminMobile")]
    public string AdminMobile { get; set; } = string.Empty;

    /// <summary>رمز ورود مدیر باشگاه</summary>
    [JsonPropertyName("adminPassword")]
    public string AdminPassword { get; set; } = string.Empty;
}

public class CompanyUpdateDto : CompanyCreateDto
{
    public int Id { get; set; }
}

public class CompanyDeleteDto
{
    public int Id { get; set; }
}
