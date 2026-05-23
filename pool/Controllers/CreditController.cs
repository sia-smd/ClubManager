using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize]
public class CreditController : BaseController
{
    private readonly CreditService _service;

    public CreditController(CreditService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult MyToday() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> MyTodayList() =>
        TryApiAsync<IncomeReportResultDto>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();
            var report = await _service.GetMyTodayAsync(companyId, userId);
            return ApiSuccessResult<IncomeReportResultDto>.Create(report, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> GetFormOptions() =>
        TryApiAsync<CreditFormOptionsDto>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var options = await _service.GetFormOptionsAsync(companyId);
            return ApiSuccessResult<CreditFormOptionsDto>.Create(options, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<CreditCreateDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<object>.Create("اطلاعات نامعتبر است");

            if (dto.TypeId <= 0 || dto.PaidTypeId <= 0 || dto.CompanyServiceId <= 0 || dto.BankId <= 0)
                return ApiFailedResult<object>.Create("لطفاً همه فیلدهای الزامی را انتخاب کنید");

            if (dto.Quantity <= 0)
                return ApiFailedResult<object>.Create("تعداد نامعتبر است");

            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();

            try
            {
                var ids = await _service.CreateAsync(dto, companyId, userId);
                var count = ids.Count;
                var message = count > 1
                    ? $"{count} رکورد با موفقیت ثبت شد"
                    : "تراکنش با موفقیت ثبت شد";
                return ApiSuccessResult<object>.Create(new { ids, count }, title: "موفق", message: message);
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });
}
