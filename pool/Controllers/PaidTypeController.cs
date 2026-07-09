using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "AdminOnly")]
public class PaidTypeController : BaseController
{
    private readonly PaidTypeService _service;

    public PaidTypeController(PaidTypeService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<ListRequestDto>? input) =>
        TryApiAsync<List<PaidTypeDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _service.GetListAsync(companyId, input?.Data?.ActiveOnly ?? false);
            return ApiSuccessResult<List<PaidTypeDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<PaidTypeCreateDto>? input) =>
        TryApiAsync<PaidTypeDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.PaidTypeName))
                return ApiFailedResult<PaidTypeDto>.Create("نام روش پرداخت الزامی است");

            var companyId = this.RequireCompanyId();

            try
            {
                var created = await _service.CreateAsync(dto, companyId);
                return ApiSuccessResult<PaidTypeDto>.Create(created, title: "موفق", message: "روش پرداخت ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<PaidTypeDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Update([FromBody] ApiResult<PaidTypeUpdateDto>? input) =>
        TryApiAsync<PaidTypeDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.PaidTypeName))
                return ApiFailedResult<PaidTypeDto>.Create("اطلاعات نامعتبر است");

            var companyId = this.RequireCompanyId();

            try
            {
                var updated = await _service.UpdateAsync(dto, companyId);
                return ApiSuccessResult<PaidTypeDto>.Create(updated, title: "موفق", message: "روش پرداخت ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<PaidTypeDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Delete([FromBody] ApiResult<PaidTypeDeleteDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var id = input?.Data?.Id ?? 0;
            if (id <= 0)
                return ApiFailedResult<object>.Create("روش پرداخت نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                await _service.DeleteAsync(id, companyId);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "روش پرداخت حذف شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });
}
