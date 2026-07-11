using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "StaffOnly")]
public class ClassOverviewController : BaseController
{
    private readonly ClassOverviewService _service;

    public ClassOverviewController(ClassOverviewService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> Classes() =>
        TryApiAsync<List<ClassOverviewDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _service.GetClassesAsync(companyId);
            return ApiSuccessResult<List<ClassOverviewDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Students([FromBody] ApiResult<ClassOverviewRequestDto>? input) =>
        TryApiAsync<List<ClassStudentOverviewDto>>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.CompanyServiceId <= 0)
                return ApiFailedResult<List<ClassStudentOverviewDto>>.Create("شناسه کلاس نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                var list = await _service.GetStudentsAsync(dto.CompanyServiceId, companyId);
                return ApiSuccessResult<List<ClassStudentOverviewDto>>.Create(list, title: "موفق");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<List<ClassStudentOverviewDto>>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> StudentDetail([FromBody] ApiResult<ClassStudentDetailRequestDto>? input) =>
        TryApiAsync<ClassStudentDetailDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.UserCompanyServiceId <= 0)
                return ApiFailedResult<ClassStudentDetailDto>.Create("شناسه شاگرد نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                var detail = await _service.GetStudentDetailAsync(dto.UserCompanyServiceId, companyId);
                return ApiSuccessResult<ClassStudentDetailDto>.Create(detail, title: "موفق");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<ClassStudentDetailDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> RemoveStudent([FromBody] ApiResult<ClassStudentRemoveRequestDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.UserCompanyServiceId <= 0)
                return ApiFailedResult<object>.Create("شناسه شاگرد نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                await _service.RemoveStudentAsync(dto.UserCompanyServiceId, companyId);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "شاگرد از کلاس حذف شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });
}
