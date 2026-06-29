using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "AdminOnly")]
public class BuffetItemController : BaseController
{
    private readonly BuffetItemService _service;

    public BuffetItemController(BuffetItemService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<ListRequestDto>? input) =>
        TryApiAsync<List<BuffetItemDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _service.GetListAsync(companyId, input?.Data?.ActiveOnly ?? false);
            return ApiSuccessResult<List<BuffetItemDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<BuffetItemCreateDto>? input) =>
        TryApiAsync<BuffetItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.ItemName))
                return ApiFailedResult<BuffetItemDto>.Create("نام ماده غذایی الزامی است");

            var companyId = this.RequireCompanyId();

            try
            {
                var created = await _service.CreateAsync(dto, companyId);
                return ApiSuccessResult<BuffetItemDto>.Create(created, title: "موفق", message: "ماده بوفه ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<BuffetItemDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Update([FromBody] ApiResult<BuffetItemUpdateDto>? input) =>
        TryApiAsync<BuffetItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.ItemName))
                return ApiFailedResult<BuffetItemDto>.Create("اطلاعات نامعتبر است");

            var companyId = this.RequireCompanyId();

            try
            {
                var updated = await _service.UpdateAsync(dto, companyId);
                return ApiSuccessResult<BuffetItemDto>.Create(updated, title: "موفق", message: "ماده بوفه ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<BuffetItemDto>.Create(ex.Message);
            }
        });
}
