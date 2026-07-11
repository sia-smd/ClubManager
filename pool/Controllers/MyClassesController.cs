using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "ClubOnly")]
public class MyClassesController : BaseController
{
    private readonly MemberClassesService _service;

    public MyClassesController(MemberClassesService service)
    {
        _service = service;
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

            try
            {
                var detail = await _service.GetMyEnrollmentDetailAsync(
                    userId, dto.UserCompanyServiceId, companyId);
                return ApiSuccessResult<ClassStudentDetailDto>.Create(detail, title: "موفق");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<ClassStudentDetailDto>.Create(ex.Message);
            }
        });
}
