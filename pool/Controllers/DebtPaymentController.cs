using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[RequirePermission(AppPermissions.RegisterIncome)]
public class DebtPaymentController : BaseController
{
    private readonly DebtPaymentService _service;

    public DebtPaymentController(DebtPaymentService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<DebtPaymentListFilterDto>? input) =>
        TryApiAsync<DebtPaymentListResultDto>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var result = await _service.GetListAsync(companyId, input?.Data);
            return ApiSuccessResult<DebtPaymentListResultDto>.Create(result, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Approve([FromBody] ApiResult<DebtPaymentReviewRequestDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.RequestId <= 0)
                return ApiFailedResult<object>.Create("شناسه درخواست نامعتبر است");

            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();
            await _service.ApproveAsync(dto.RequestId, companyId, userId, dto.ReviewNote);
            return ApiSuccessResult<object>.Create(new { }, title: "موفق", message: "پرداخت تأیید و در حساب ثبت شد");
        });

    [HttpPost]
    public Task<IActionResult> Reject([FromBody] ApiResult<DebtPaymentReviewRequestDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.RequestId <= 0)
                return ApiFailedResult<object>.Create("شناسه درخواست نامعتبر است");

            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();
            await _service.RejectAsync(dto.RequestId, companyId, userId, dto.ReviewNote);
            return ApiSuccessResult<object>.Create(new { }, title: "موفق", message: "درخواست رد شد");
        });
}
