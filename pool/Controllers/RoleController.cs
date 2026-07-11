using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "AdminOnly")]
public class RoleController : BaseController
{
    private readonly RoleService _service;

    public RoleController(RoleService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List() =>
        TryApiAsync<List<RoleListItemDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _service.GetListAsync(companyId);
            return ApiSuccessResult<List<RoleListItemDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<RoleCreateDto>? input) =>
        TryApiAsync<RoleListItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<RoleListItemDto>.Create("اطلاعات نامعتبر است");

            try
            {
                var created = await _service.CreateAsync(dto);
                return ApiSuccessResult<RoleListItemDto>.Create(created, title: "موفق", message: "نقش ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<RoleListItemDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Update([FromBody] ApiResult<RoleUpdateDto>? input) =>
        TryApiAsync<RoleListItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0)
                return ApiFailedResult<RoleListItemDto>.Create("اطلاعات نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                var updated = await _service.UpdateAsync(dto, companyId);
                return ApiSuccessResult<RoleListItemDto>.Create(updated, title: "موفق", message: "نقش ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<RoleListItemDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Delete([FromBody] ApiResult<RoleDeleteDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var id = input?.Data?.Id ?? 0;
            if (id <= 0)
                return ApiFailedResult<object>.Create("نقش نامعتبر است");

            try
            {
                await _service.DeleteAsync(id);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "نقش حذف شد");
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
                return ApiFailedResult<object>.Create("نقش نامعتبر است");

            try
            {
                await _service.SetActiveAsync(dto.Id, dto.IsActive);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "وضعیت ذخیره شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });
}
