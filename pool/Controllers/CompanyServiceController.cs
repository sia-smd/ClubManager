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

    public CompanyServiceController(CompanyServiceService service)
    {
        _service = service;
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
            try
            {
                var created = await _service.CreateAsync(dto, companyId);
                return ApiSuccessResult<CompanyServiceDto>.Create(created, title: "موفق", message: "پکیج ثبت شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<CompanyServiceDto>.Create(ex.Message);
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
            try
            {
                var updated = await _service.UpdateAsync(dto, companyId);
                return ApiSuccessResult<CompanyServiceDto>.Create(updated, title: "موفق", message: "پکیج ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<CompanyServiceDto>.Create(ex.Message);
            }
        });
}
