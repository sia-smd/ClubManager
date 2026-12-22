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
    /// <summary>مبلغی که مشتری الان پرداخت می‌کند. null = پرداخت کامل قیمت دوره. صفر = کل مبلغ بدهی.</summary>
    public long? PaidAmount { get; set; }
    public int? CustomerUserId { get; set; }
    public string? CustomerMobile { get; set; }
    public string? CustomerFirstName { get; set; }
    public string? CustomerLastName { get; set; }
    public string? EnrollmentStartDate { get; set; }
    /// <summary>دیگر استفاده نمی‌شود؛ جلسات از بازه و روزهای پکیج ساخته می‌شوند.</summary>
    public int? SessionsCount { get; set; }
}

public class BuffetStaffItemDto
{
    public int Id { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public int StockQuantity { get; set; }
    public long SellingPrice { get; set; }
}

public class BuffetFormOptionsDto
{
    public List<BuffetStaffItemDto> Items { get; set; } = [];
    public List<LookupItemDto> PaidTypes { get; set; } = [];
}

public class BuffetCartLineDto
{
    public int BuffetItemId { get; set; }
    public int Quantity { get; set; }
}

public class BuffetPurchaseCreateDto
{
    public string? PaidDate { get; set; }
    public int PaidTypeId { get; set; }
    public string? TransactionNumber { get; set; }
    public int? CustomerUserId { get; set; }
    public string? CustomerMobile { get; set; }
    public string? CustomerFirstName { get; set; }
    public string? CustomerLastName { get; set; }
    public List<BuffetCartLineDto> Lines { get; set; } = [];
}

public class MyStorePurchaseListItemDto
{
    public long CreditId { get; set; }
    public string? PaidDate { get; set; }
    public string? CreateDate { get; set; }
    public long TotalFinalPrice { get; set; }
    public string? PaidTypeName { get; set; }
    public string? Description { get; set; }
    public List<MyStorePurchaseLineDto> Lines { get; set; } = [];
}

public class MyStorePurchaseLineDto
{
    public string ItemName { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public int Quantity { get; set; }
    public long UnitPrice { get; set; }
    public long LineTotal { get; set; }
}

public class CreditDetailRequestDto
{
    public long CreditId { get; set; }
}

public class CreditBuffetDetailDto
{
    public long CreditId { get; set; }
    public bool HaveBuffetLines { get; set; }
    public string? ServiceName { get; set; }
    public string? TypeServiceName { get; set; }
    public string? BankName { get; set; }
    public string? PaidTypeName { get; set; }
    public string? SiteName { get; set; }
    public string? TransactionNumber { get; set; }
    public string? PaidDate { get; set; }
    public string? CustomerName { get; set; }
    public long PriceAmount { get; set; }
    public long Discount { get; set; }
    public string? Description { get; set; }
    public long TotalFinalPrice { get; set; }
    public List<CreditDetailLineDto> Lines { get; set; } = [];
}

public class CreditDetailLineDto
{
    public string ItemName { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public int Quantity { get; set; }
    public long UnitPrice { get; set; }
    public long Price { get; set; }
    public long Discount { get; set; }
}
