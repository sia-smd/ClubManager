namespace pool.Models.Dtos.Admin;

public class CreditFormOptionsDto
{
    public List<LookupItemDto> TypeServices { get; set; } = [];
    public List<LookupItemDto> PaidTypes { get; set; } = [];
    public List<CompanyServiceOptionDto> CompanyServices { get; set; } = [];
    public List<LookupItemDto> Banks { get; set; } = [];
    public List<LookupItemDto> DiscountSites { get; set; } = [];
}

public class LookupItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class CreditCreateDto
{
    public string PaidDate { get; set; } = string.Empty;
    public int TypeId { get; set; }
    public int PaidTypeId { get; set; }
    public int CompanyServiceId { get; set; }
    public int BankId { get; set; }
    public int? DiscountSiteId { get; set; }
    public string? TransactionNumber { get; set; }
    public int Quantity { get; set; } = 1;
    public long SalePricePerUnit { get; set; }
}
