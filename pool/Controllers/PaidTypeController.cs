using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    private int? GetCompanyIdFromClaims()
    {
        var value = User.FindFirst("CompanyId")?.Value;
        return int.TryParse(value, out var id) ? id : null;
    }

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<ListRequestDto>? input) =>
        TryApiAsync<List<PaidTypeDto>>(async () =>
        {
            var list = await _service.GetListAsync(input?.Data?.ActiveOnly ?? false);
            return ApiSuccessResult<List<PaidTypeDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Create([FromBody] ApiResult<PaidTypeCreateDto>? input) =>
        TryApiAsync<PaidTypeDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.PaidTypeName))
                return ApiFailedResult<PaidTypeDto>.Create("نام روش پرداخت الزامی است");

            if (dto.CompanyId <= 0)
            {
                var companyId = GetCompanyIdFromClaims();
                if (companyId is null or <= 0)
                    return ApiFailedResult<PaidTypeDto>.Create("شناسه شرکت الزامی است");
                dto.CompanyId = companyId.Value;
            }

            try
            {
                var created = await _service.CreateAsync(dto);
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
            try
            {
                var updated = await _service.UpdateAsync(dto);
                return ApiSuccessResult<PaidTypeDto>.Create(updated, title: "موفق", message: "روش پرداخت ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<PaidTypeDto>.Create(ex.Message);
            }
        });
}
