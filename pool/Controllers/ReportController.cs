using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[RequirePermission(AppPermissions.ViewIncomeReports)]
public class ReportController : BaseController
{
    private readonly IncomeReportService _service;

    public ReportController(IncomeReportService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Income() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> TodayIncome() =>
        TryApiAsync<IncomeReportResultDto>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var report = await _service.GetTodayDetailAsync(companyId);
            return ApiSuccessResult<IncomeReportResultDto>.Create(report, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> IncomeDetail([FromBody] ApiResult<IncomeDateRangeDto>? input) =>
        TryApiAsync<IncomeReportResultDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<IncomeReportResultDto>.Create("بازه تاریخ نامعتبر است");

            var companyId = this.RequireCompanyId();
            var (from, to) = IncomeReportService.ParseDateRange(dto.FromDate, dto.ToDate);
            var report = await _service.GetDetailAsync(companyId, from, to);
            return ApiSuccessResult<IncomeReportResultDto>.Create(report, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> IncomeCharts([FromBody] ApiResult<IncomeDateRangeDto>? input) =>
        TryApiAsync<IncomeChartsResultDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<IncomeChartsResultDto>.Create("بازه تاریخ نامعتبر است");

            var companyId = this.RequireCompanyId();
            var (from, to) = IncomeReportService.ParseDateRange(dto.FromDate, dto.ToDate);
            var charts = await _service.GetChartsAsync(companyId, from, to);
            return ApiSuccessResult<IncomeChartsResultDto>.Create(charts, title: "موفق");
        });
}
