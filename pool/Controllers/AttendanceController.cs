using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "StaffOnly")]
public class AttendanceController : BaseController
{
    private readonly AttendanceService _service;

    public AttendanceController(AttendanceService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> TodayClasses() =>
        TryApiAsync<List<TodayClassDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _service.GetTodayClassesAsync(companyId);
            return ApiSuccessResult<List<TodayClassDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Students([FromBody] ApiResult<AttendanceListRequestDto>? input) =>
        TryApiAsync<List<AttendanceStudentDto>>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.ClassScheduleId <= 0)
                return ApiFailedResult<List<AttendanceStudentDto>>.Create("شناسه کلاس نامعتبر است");

            var companyId = this.RequireCompanyId();
            DateOnly? date = null;
            if (!string.IsNullOrWhiteSpace(dto.Date))
            {
                date = DateParseHelper.ParseToDateOnly(dto.Date);
            }

            try
            {
                var list = await _service.GetStudentsAsync(dto.ClassScheduleId, companyId, date);
                return ApiSuccessResult<List<AttendanceStudentDto>>.Create(list, title: "موفق");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<List<AttendanceStudentDto>>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Mark([FromBody] ApiResult<MarkAttendanceRequestDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.UserCompanyServiceId <= 0)
                return ApiFailedResult<object>.Create("اطلاعات نامعتبر است");

            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();
            try
            {
                await _service.MarkAttendanceAsync(dto, companyId, userId);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "حضور ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });
}
