using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "AdminOnly")]
public class DiscountSiteController : BaseController
{
    private readonly DiscountSiteService _service;

    public DiscountSiteController(DiscountSiteService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<ListRequestDto>? input) =>
        TryApiAsync<List<DiscountSiteDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _service.GetListAsync(companyId, input?.Data?.ActiveOnly ?? false);
            return ApiSuccessResult<List<DiscountSiteDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<DiscountSiteCreateDto>? input) =>
        TryApiAsync<DiscountSiteDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.SiteName))
                return ApiFailedResult<DiscountSiteDto>.Create("نام سایت الزامی است");

            var companyId = this.RequireCompanyId();
            try
            {
                var created = await _service.CreateAsync(dto, companyId);
                return ApiSuccessResult<DiscountSiteDto>.Create(created, title: "موفق", message: "سایت تخفیفی ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<DiscountSiteDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Update([FromBody] ApiResult<DiscountSiteUpdateDto>? input) =>
        TryApiAsync<DiscountSiteDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0 || string.IsNullOrWhiteSpace(dto.SiteName))
                return ApiFailedResult<DiscountSiteDto>.Create("اطلاعات نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                var updated = await _service.UpdateAsync(dto, companyId);
                return ApiSuccessResult<DiscountSiteDto>.Create(updated, title: "موفق", message: "سایت تخفیفی ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<DiscountSiteDto>.Create(ex.Message);
            }
        });
}
