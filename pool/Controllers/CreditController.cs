using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "StaffOnly")]
public class CreditController : BaseController
{
    private readonly CreditService _service;
    private readonly MemberService _memberService;

    public CreditController(CreditService service, MemberService memberService)
    {
        _service = service;
        _memberService = memberService;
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
    public Task<IActionResult> GetBuffetOptions() =>
        TryApiAsync<BuffetFormOptionsDto>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var options = await _service.GetBuffetFormOptionsAsync(companyId);
            return ApiSuccessResult<BuffetFormOptionsDto>.Create(options, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> CreateBuffetPurchase([FromBody] ApiResult<BuffetPurchaseCreateDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<object>.Create("اطلاعات نامعتبر است");

            if (dto.PaidTypeId <= 0)
                return ApiFailedResult<object>.Create("روش پرداخت را انتخاب کنید");

            if (dto.Lines is null || dto.Lines.Count == 0)
                return ApiFailedResult<object>.Create("سبد خرید خالی است");

            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();

            try
            {
                var creditId = await _service.CreateBuffetPurchaseAsync(dto, companyId, userId);
                return ApiSuccessResult<object>.Create(
                    new { id = creditId },
                    title: "موفق",
                    message: "خرید بوفه با موفقیت ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> GetBuffetDetails([FromBody] ApiResult<CreditDetailRequestDto>? input) =>
        TryApiAsync<CreditBuffetDetailDto>(async () =>
        {
            var creditId = input?.Data?.CreditId ?? 0;
            if (creditId <= 0)
                return ApiFailedResult<CreditBuffetDetailDto>.Create("شناسه تراکنش نامعتبر است");

            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();
            var isAdmin = AdminClaims.IsAdmin(User);

            var details = await _service.GetBuffetCreditDetailsAsync(creditId, companyId, userId, isAdmin);
            if (details is null)
                return ApiFailedResult<CreditBuffetDetailDto>.Create("جزئیات یافت نشد یا دسترسی ندارید");

            return ApiSuccessResult<CreditBuffetDetailDto>.Create(details, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> LookupCustomer([FromBody] ApiResult<CustomerLookupRequestDto>? input) =>
        TryApiAsync<CustomerLookupResultDto>(async () =>
        {
            var mobile = input?.Data?.Mobile;
            if (string.IsNullOrWhiteSpace(mobile))
                return ApiFailedResult<CustomerLookupResultDto>.Create("شماره موبایل الزامی است");

            var companyId = this.RequireCompanyId();
            try
            {
                var result = await _memberService.LookupByMobileAsync(mobile, companyId);
                return ApiSuccessResult<CustomerLookupResultDto>.Create(result, title: "موفق");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<CustomerLookupResultDto>.Create(ex.Message);
            }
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
