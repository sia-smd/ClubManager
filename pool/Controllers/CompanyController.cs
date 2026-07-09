using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using pool.Configuration;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "SuperAdminOnly")]
public class CompanyController : BaseController
{
    private readonly CompanyAdminService _service;
    private readonly ChatOptions _chatOptions;

    public CompanyController(CompanyAdminService service, IOptions<ChatOptions> chatOptions)
    {
        _service = service;
        _chatOptions = chatOptions.Value;
    }

    [HttpGet]
    public IActionResult Index()
    {
        ViewBag.HasChat = _chatOptions.IsActive;
        return TryView(() => View());
    }

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<ListRequestDto>? input) =>
        TryApiAsync<List<CompanyListItemDto>>(async () =>
        {
            var list = await _service.GetListAsync(input?.Data?.ActiveOnly ?? false);
            return ApiSuccessResult<List<CompanyListItemDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<CompanyCreateDto>? input) =>
        TryApiAsync<CompanyListItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.CompanyName))
                return ApiFailedResult<CompanyListItemDto>.Create("نام باشگاه الزامی است");

            var createdByUserId = this.RequireUserId();
            try
            {
                var created = await _service.CreateAsync(dto, createdByUserId);
                return ApiSuccessResult<CompanyListItemDto>.Create(created, title: "موفق", message: "باشگاه ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<CompanyListItemDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Update([FromBody] ApiResult<CompanyUpdateDto>? input) =>
        TryApiAsync<CompanyListItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.CompanyName))
                return ApiFailedResult<CompanyListItemDto>.Create("اطلاعات نامعتبر است");

            try
            {
                var updated = await _service.UpdateAsync(dto);
                return ApiSuccessResult<CompanyListItemDto>.Create(updated, title: "موفق", message: "باشگاه ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<CompanyListItemDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Delete([FromBody] ApiResult<CompanyDeleteDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var id = input?.Data?.Id ?? 0;
            if (id <= 0)
                return ApiFailedResult<object>.Create("شناسه نامعتبر است");

            try
            {
                await _service.DeleteAsync(id);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "باشگاه غیرفعال شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });
}
