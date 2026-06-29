namespace pool.Models.Dtos.Admin;

public class BuffetItemDto
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public string? Category { get; set; }
    public int Quantity { get; set; }
    public string? Unit { get; set; }
    public long PurchasePrice { get; set; }
    public long SellingPrice { get; set; }
    public int? MinStockQuantity { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public bool IsActive { get; set; }
}

public class BuffetItemCreateDto
{
    public string ItemName { get; set; } = string.Empty;
    public string? Category { get; set; }
    public int Quantity { get; set; }
    public string? Unit { get; set; }
    public long PurchasePrice { get; set; }
    public long SellingPrice { get; set; }
    public int? MinStockQuantity { get; set; }
    public string? ExpiryDate { get; set; }
    public bool IsActive { get; set; } = true;
}

public class BuffetItemUpdateDto : BuffetItemCreateDto
{
    public int Id { get; set; }
}
