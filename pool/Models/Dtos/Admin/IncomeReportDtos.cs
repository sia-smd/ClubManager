namespace pool.Models.Dtos.Admin;

public class IncomeSummaryRowDto
{
    public string ServiceName { get; set; } = string.Empty;
    public string? TypeServiceName { get; set; }
    public string? BankName { get; set; }
    public string? SiteName { get; set; }
    public string? PaidTypeName { get; set; }
    public long TotalFinalPrice { get; set; }
    public long TotalDiscount { get; set; }
    public long TotalPriceAmount { get; set; }
    public int Count { get; set; }
}

public class IncomeDetailRowDto
{
    public long Id { get; set; }
    public string? PaidDate { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string? TypeServiceName { get; set; }
    public string? BankName { get; set; }
    public string? SiteName { get; set; }
    public string? PaidTypeName { get; set; }
    public string? TransactionNumber { get; set; }
    public long FinalPrice { get; set; }
    public long Discount { get; set; }
    public long PriceAmount { get; set; }
    public bool HaveDetail { get; set; }
}

public class IncomeReportResultDto
{
    public List<IncomeSummaryRowDto> SummaryRows { get; set; } = [];
    public List<IncomeDetailRowDto> DetailRows { get; set; } = [];
    public long GrandTotalFinalPrice { get; set; }
    public long GrandTotalDiscount { get; set; }
    public long GrandTotalPriceAmount { get; set; }
    public int TotalCount { get; set; }
}

public class IncomeDateRangeDto
{
    public string FromDate { get; set; } = string.Empty;
    public string ToDate { get; set; } = string.Empty;
}

public class DailyIncomeChartPointDto
{
    public string Date { get; set; } = string.Empty;
    public string DateLabel { get; set; } = string.Empty;
    public long TotalPriceAmount { get; set; }
}

public class TypeServiceSalesChartPointDto
{
    public string TypeServiceName { get; set; } = string.Empty;
    public int SalesCount { get; set; }
    public long TotalAmount { get; set; }
}

public class IncomeChartsResultDto
{
    public List<DailyIncomeChartPointDto> DailyIncome { get; set; } = [];
    public List<TypeServiceSalesChartPointDto> TypeServiceSales { get; set; } = [];
}
