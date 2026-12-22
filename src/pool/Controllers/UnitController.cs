using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[RequirePermission(AppPermissions.ManageUnits)]
public class UnitController : BaseController
{
    private readonly UnitService _service;

    public UnitController(UnitService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List() =>
        TryApiAsync<List<UnitListItemDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _service.GetListAsync(companyId);
            return ApiSuccessResult<List<UnitListItemDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<UnitCreateDto>? input) =>
        TryApiAsync<UnitListItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.UnitName))
                return ApiFailedResult<UnitListItemDto>.Create("نام واحد الزامی است");

            var companyId = this.RequireCompanyId();
            var created = await _service.CreateAsync(dto, companyId);
            return ApiSuccessResult<UnitListItemDto>.Create(created, title: "موفق", message: "واحد ثبت شد");
        });

    [HttpPost]
    public Task<IActionResult> Update([FromBody] ApiResult<UnitUpdateDto>? input) =>
        TryApiAsync<UnitListItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.UnitName))
                return ApiFailedResult<UnitListItemDto>.Create("اطلاعات نامعتبر است");

            var companyId = this.RequireCompanyId();
            var updated = await _service.UpdateAsync(dto, companyId);
            return ApiSuccessResult<UnitListItemDto>.Create(updated, title: "موفق", message: "واحد ویرایش شد");
        });

    [HttpPost]
    public Task<IActionResult> Delete([FromBody] ApiResult<UnitDeleteDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var id = input?.Data?.Id ?? 0;
            if (id <= 0)
                return ApiFailedResult<object>.Create("واحد نامعتبر است");

            var companyId = this.RequireCompanyId();
            await _service.DeleteAsync(id, companyId);
            return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "واحد حذف شد");
        });
}
