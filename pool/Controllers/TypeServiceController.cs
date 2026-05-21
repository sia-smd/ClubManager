using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "AdminOnly")]
public class TypeServiceController : BaseController
{
    private readonly TypeServiceService _service;

    public TypeServiceController(TypeServiceService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<ListRequestDto>? input) =>
        TryApiAsync<List<TypeServiceDto>>(async () =>
        {
            var list = await _service.GetListAsync(input?.Data?.ActiveOnly ?? false);
            return ApiSuccessResult<List<TypeServiceDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> GetNextId() =>
        TryApiAsync<object>(async () =>
        {
            var nextId = await _service.GetNextIdAsync();
            return ApiSuccessResult<object>.Create(new { nextId }, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<TypeServiceCreateDto>? input) =>
        TryApiAsync<TypeServiceDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.TypeServiceName))
                return ApiFailedResult<TypeServiceDto>.Create("نام مدل پکیج الزامی است");

            if (dto.Id <= 0)
                dto.Id = await _service.GetNextIdAsync();

            try
            {
                var created = await _service.CreateAsync(dto);
                return ApiSuccessResult<TypeServiceDto>.Create(created, title: "موفق", message: "مدل پکیج ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<TypeServiceDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Update([FromBody] ApiResult<TypeServiceUpdateDto>? input) =>
        TryApiAsync<TypeServiceDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.TypeServiceName))
                return ApiFailedResult<TypeServiceDto>.Create("اطلاعات نامعتبر است");
            try
            {
                var updated = await _service.UpdateAsync(dto);
                return ApiSuccessResult<TypeServiceDto>.Create(updated, title: "موفق", message: "مدل پکیج ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<TypeServiceDto>.Create(ex.Message);
            }
        });
}
