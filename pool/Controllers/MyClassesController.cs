using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[RequirePermission(AppPermissions.ViewOwnClasses)]
public class MyClassesController : BaseController
{
    private readonly MemberClassesService _service;
    private readonly IWebHostEnvironment _env;

    public MyClassesController(MemberClassesService service, IWebHostEnvironment env)
    {
        _service = service;
        _env = env;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List() =>
        TryApiAsync<List<MyClassEnrollmentDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();
            var list = await _service.GetMyEnrollmentsAsync(userId, companyId);
            return ApiSuccessResult<List<MyClassEnrollmentDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Detail([FromBody] ApiResult<MyClassDetailRequestDto>? input) =>
        TryApiAsync<ClassStudentDetailDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.UserCompanyServiceId <= 0)
                return ApiFailedResult<ClassStudentDetailDto>.Create("شناسه کلاس نامعتبر است");

            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();

            var detail = await _service.GetMyEnrollmentDetailAsync(
                userId, dto.UserCompanyServiceId, companyId);
            return ApiSuccessResult<ClassStudentDetailDto>.Create(detail, title: "موفق");
        });

    [HttpPost]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public Task<IActionResult> PayDebt(
        [FromForm] int userCompanyServiceId,
        [FromForm] long amount,
        [FromForm] IFormFile? receipt) =>
        TryApiAsync<PayDebtResultDto>(async () =>
        {
            if (userCompanyServiceId <= 0)
                return ApiFailedResult<PayDebtResultDto>.Create("شناسه کلاس نامعتبر است");

            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();

            var result = await _service.PayDebtAsync(
                userId, companyId, userCompanyServiceId, amount, receipt!, _env);

            return ApiSuccessResult<PayDebtResultDto>.Create(
                result,
                title: "ثبت شد",
                message: "درخواست پرداخت بدهی ثبت شد و پس از تأیید باشگاه در حساب شما اعمال می‌شود.");
        });
}
