using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "AdminOnly")]
public class CompanyServiceController : BaseController
{
    private readonly CompanyServiceService _service;
    private readonly ClassScheduleService _scheduleService;

    public CompanyServiceController(CompanyServiceService service, ClassScheduleService scheduleService)
    {
        _service = service;
        _scheduleService = scheduleService;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<ListRequestDto>? input) =>
        TryApiAsync<List<CompanyServiceDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _service.GetListAsync(companyId, input?.Data?.ActiveOnly ?? false);
            return ApiSuccessResult<List<CompanyServiceDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<CompanyServiceCreateDto>? input) =>
        TryApiAsync<CompanyServiceDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.ServiceName))
                return ApiFailedResult<CompanyServiceDto>.Create("نام پکیج الزامی است");
            if (dto.Price < 0)
                return ApiFailedResult<CompanyServiceDto>.Create("قیمت نامعتبر است");

            var companyId = this.RequireCompanyId();
            var byUserId = this.RequireUserId();
            try
            {
                var created = await _service.CreateAsync(dto, companyId, byUserId);
                return ApiSuccessResult<CompanyServiceDto>.Create(created, title: "موفق", message: "پکیج ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<CompanyServiceDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Delete([FromBody] ApiResult<CompanyServiceDeleteDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var id = input?.Data?.Id ?? 0;
            if (id <= 0)
                return ApiFailedResult<object>.Create("شناسه نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                await _service.DeleteAsync(id, companyId);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "پکیج غیرفعال شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> SetActive([FromBody] ApiResult<SetActiveDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0)
                return ApiFailedResult<object>.Create("شناسه نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                await _service.SetActiveAsync(dto.Id, companyId, dto.IsActive);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "وضعیت ذخیره شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Update([FromBody] ApiResult<CompanyServiceUpdateDto>? input) =>
        TryApiAsync<CompanyServiceDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.ServiceName))
                return ApiFailedResult<CompanyServiceDto>.Create("اطلاعات نامعتبر است");

            var companyId = this.RequireCompanyId();
            var byUserId = this.RequireUserId();
            try
            {
                var updated = await _service.UpdateAsync(dto, companyId, byUserId);
                return ApiSuccessResult<CompanyServiceDto>.Create(updated, title: "موفق", message: "پکیج ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<CompanyServiceDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> GetSchedule([FromBody] ApiResult<CompanyServiceIdDto>? input) =>
        TryApiAsync<ClassScheduleDto?>(async () =>
        {
            var id = input?.Data?.CompanyServiceId ?? 0;
            if (id <= 0)
                return ApiFailedResult<ClassScheduleDto?>.Create("شناسه نامعتبر است");

            var companyId = this.RequireCompanyId();
            var schedule = await _scheduleService.GetByCompanyServiceAsync(id, companyId);
            return ApiSuccessResult<ClassScheduleDto?>.Create(schedule, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> SaveSchedule([FromBody] ApiResult<ClassScheduleSaveDto>? input) =>
        TryApiAsync<ClassScheduleDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.CompanyServiceId <= 0)
                return ApiFailedResult<ClassScheduleDto>.Create("اطلاعات نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                var saved = await _scheduleService.SaveAsync(dto, companyId);
                return ApiSuccessResult<ClassScheduleDto>.Create(saved, title: "موفق", message: "برنامه کلاس ذخیره شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<ClassScheduleDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> StaffOptions() =>
        TryApiAsync<List<StaffOptionDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _scheduleService.GetStaffOptionsAsync(companyId);
            return ApiSuccessResult<List<StaffOptionDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Teachers([FromBody] ApiResult<CompanyServiceIdDto>? input) =>
        TryApiAsync<List<ClassTeacherItemDto>>(async () =>
        {
            var id = input?.Data?.CompanyServiceId ?? 0;
            if (id <= 0)
                return ApiFailedResult<List<ClassTeacherItemDto>>.Create("شناسه نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                var list = await _scheduleService.GetTeachersAsync(id, companyId);
                return ApiSuccessResult<List<ClassTeacherItemDto>>.Create(list, title: "موفق");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<List<ClassTeacherItemDto>>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> AddTeacher([FromBody] ApiResult<ClassTeacherAddRequestDto>? input) =>
        TryApiAsync<ClassTeacherItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.CompanyServiceId <= 0 || dto.UserId <= 0)
                return ApiFailedResult<ClassTeacherItemDto>.Create("اطلاعات نامعتبر است");

            var companyId = this.RequireCompanyId();
            var byUserId = this.RequireUserId();
            try
            {
                var item = await _scheduleService.AddTeacherAsync(dto, companyId, byUserId);
                return ApiSuccessResult<ClassTeacherItemDto>.Create(item, title: "موفق", message: "استاد اضافه شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<ClassTeacherItemDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> RemoveTeacher([FromBody] ApiResult<ClassTeacherRemoveRequestDto>? input) =>
        TryApiAsync<ClassTeacherItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.ClassTeacherId <= 0)
                return ApiFailedResult<ClassTeacherItemDto>.Create("شناسه نامعتبر است");

            var companyId = this.RequireCompanyId();
            var byUserId = this.RequireUserId();
            try
            {
                var item = await _scheduleService.RemoveTeacherAsync(dto, companyId, byUserId);
                return ApiSuccessResult<ClassTeacherItemDto>.Create(item, title: "موفق", message: "استاد حذف شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<ClassTeacherItemDto>.Create(ex.Message);
            }
        });
}
