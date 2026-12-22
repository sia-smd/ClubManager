using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class IncomeReportService
{
    private readonly PoolManagerContext _db;

    public IncomeReportService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<IncomeReportResultDto> GetTodaySummaryAsync(int companyId)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return await GetSummaryAsync(companyId, today, today);
    }

    public async Task<IncomeReportResultDto> GetTodayDetailAsync(int companyId)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return await GetDetailAsync(companyId, today, today);
    }

    public async Task<IncomeReportResultDto> GetSummaryAsync(int companyId, DateOnly from, DateOnly to)
    {
        var baseQuery = BuildBaseQuery(companyId, from, to);

        var summaryRows = await baseQuery
            .GroupBy(c => new
            {
                ServiceName = c.HaveDetail
                    ? BuffetLabels.DisplayName
                    : (c.CompanyService != null ? c.CompanyService.ServiceName : "نامشخص"),
                TypeServiceName = c.Type != null ? c.Type.TypeServiceName : null,
                BankName = c.Bank != null ? c.Bank.BankName : null,
                SiteName = c.DiscountSite != null ? c.DiscountSite.SiteName : null,
                PaidTypeName = c.PaidType != null ? c.PaidType.PaidTypeName : null
            })
            .Select(g => new IncomeSummaryRowDto
            {
                ServiceName = g.Key.ServiceName,
                TypeServiceName = g.Key.TypeServiceName,
                BankName = g.Key.BankName,
                SiteName = g.Key.SiteName,
                PaidTypeName = g.Key.PaidTypeName,
                TotalFinalPrice = g.Sum(x => x.FinalPrice ?? 0),
                TotalDiscount = g.Sum(x => x.Discount ?? 0),
                TotalPriceAmount = g.Sum(x => x.PriceAmount ?? 0),
                Count = g.Count()
            })
            .OrderBy(x => x.ServiceName)
            .ToListAsync();

        return BuildResult(summaryRows, []);
    }

    public async Task<IncomeReportResultDto> GetDetailAsync(int companyId, DateOnly from, DateOnly to)
    {
        var baseQuery = BuildBaseQuery(companyId, from, to);

        var detailRows = await baseQuery
            .OrderByDescending(c => c.PaidDate)
            .ThenByDescending(c => c.Id)
            .Select(c => new IncomeDetailRowDto
            {
                Id = c.Id,
                PaidDate = c.PaidDate.HasValue ? c.PaidDate.Value.ToString("yyyy-MM-dd") : null,
                ServiceName = c.HaveDetail
                    ? BuffetLabels.DisplayName
                    : (c.CompanyService != null ? c.CompanyService.ServiceName : "نامشخص"),
                TypeServiceName = c.Type != null ? c.Type.TypeServiceName : null,
                BankName = c.Bank != null ? c.Bank.BankName : null,
                SiteName = c.DiscountSite != null ? c.DiscountSite.SiteName : null,
                PaidTypeName = c.PaidType != null ? c.PaidType.PaidTypeName : null,
                TransactionNumber = c.TransactionNumber,
                FinalPrice = c.FinalPrice ?? 0,
                Discount = c.Discount ?? 0,
                PriceAmount = c.PriceAmount ?? 0,
                HaveDetail = c.HaveDetail
            })
            .ToListAsync();

        return BuildResult([], detailRows);
    }

    private IQueryable<Credit> BuildBaseQuery(int companyId, DateOnly from, DateOnly to) =>
        _db.Credits
            .AsNoTracking()
            .Where(c =>
                c.PaidDate >= from &&
                c.PaidDate <= to &&
                (
                    (c.CompanyService != null && c.CompanyService.CompanyId == companyId) ||
                    (c.HaveDetail && c.CreditDetails.Any(d => d.BuffetItem.CompanyId == companyId))
                ));

    private static IncomeReportResultDto BuildResult(
        List<IncomeSummaryRowDto> summaryRows,
        List<IncomeDetailRowDto> detailRows)
    {
        if (detailRows.Count > 0)
        {
            return new IncomeReportResultDto
            {
                DetailRows = detailRows,
                GrandTotalFinalPrice = detailRows.Sum(x => x.FinalPrice),
                GrandTotalDiscount = detailRows.Sum(x => x.Discount),
                GrandTotalPriceAmount = detailRows.Sum(x => x.PriceAmount),
                TotalCount = detailRows.Count
            };
        }

        return new IncomeReportResultDto
        {
            SummaryRows = summaryRows,
            GrandTotalFinalPrice = summaryRows.Sum(x => x.TotalFinalPrice),
            GrandTotalDiscount = summaryRows.Sum(x => x.TotalDiscount),
            GrandTotalPriceAmount = summaryRows.Sum(x => x.TotalPriceAmount),
            TotalCount = summaryRows.Sum(x => x.Count)
        };
    }

    public async Task<IncomeChartsResultDto> GetChartsAsync(int companyId, DateOnly from, DateOnly to)
    {
        var baseQuery = BuildBaseQuery(companyId, from, to);

        var dailyIncome = await baseQuery
            .Where(c => c.PaidDate != null)
            .GroupBy(c => c.PaidDate!.Value)
            .Select(g => new
            {
                Date = g.Key,
                TotalPriceAmount = g.Sum(x => x.PriceAmount ?? 0)
            })
            .OrderBy(x => x.Date)
            .ToListAsync();

        var typeServiceSales = await baseQuery
            .GroupBy(c => c.Type != null ? c.Type.TypeServiceName : null)
            .Select(g => new TypeServiceSalesChartPointDto
            {
                TypeServiceName = g.Key ?? "نامشخص",
                SalesCount = g.Count(),
                TotalAmount = g.Sum(x => x.FinalPrice ?? 0)
            })
            .OrderByDescending(x => x.TotalAmount)
            .ToListAsync();

        return new IncomeChartsResultDto
        {
            DailyIncome = dailyIncome.Select(x => new DailyIncomeChartPointDto
            {
                Date = x.Date.ToString("yyyy-MM-dd"),
                DateLabel = JalaliDateHelper.FormatDate(x.Date),
                TotalPriceAmount = x.TotalPriceAmount
            }).ToList(),
            TypeServiceSales = typeServiceSales
        };
    }

    public static (DateOnly from, DateOnly to) ParseDateRange(string? fromDate, string? toDate)
    {
        var from = DateParseHelper.ParseToDateOnly(fromDate);
        var to = DateParseHelper.ParseToDateOnly(toDate, from);
        if (to < from)
            (from, to) = (to, from);
        return (from, to);
    }
}
