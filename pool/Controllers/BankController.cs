using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "AdminOnly")]
public class BankController : BaseController
{
    private readonly BankService _service;

    public BankController(BankService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<ListRequestDto>? input) =>
        TryApiAsync<List<BankDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _service.GetListAsync(companyId, input?.Data?.ActiveOnly ?? false);
            return ApiSuccessResult<List<BankDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<BankCreateDto>? input) =>
        TryApiAsync<BankDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.BankName))
                return ApiFailedResult<BankDto>.Create("نام بانک الزامی است");

            var companyId = this.RequireCompanyId();
            try
            {
                var created = await _service.CreateAsync(dto, companyId);
                return ApiSuccessResult<BankDto>.Create(created, title: "موفق", message: "بانک ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<BankDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Update([FromBody] ApiResult<BankUpdateDto>? input) =>
        TryApiAsync<BankDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.BankName))
                return ApiFailedResult<BankDto>.Create("اطلاعات نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                var updated = await _service.UpdateAsync(dto, companyId);
                return ApiSuccessResult<BankDto>.Create(updated, title: "موفق", message: "بانک ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<BankDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Delete([FromBody] ApiResult<BankDeleteDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var id = input?.Data?.Id ?? 0;
            if (id <= 0)
                return ApiFailedResult<object>.Create("بانک نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                await _service.DeleteAsync(id, companyId);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "بانک حذف شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });
}
