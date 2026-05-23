using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize(Policy = "AdminOnly")]
public class UserController : BaseController
{
    private readonly UserService _service;

    public UserController(UserService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Create() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List() =>
        TryApiAsync<List<UserListItemDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _service.GetListAsync(companyId);
            return ApiSuccessResult<List<UserListItemDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> GetRoles() =>
        TryApiAsync<List<RoleOptionDto>>(async () =>
        {
            var roles = await _service.GetRolesAsync();
            return ApiSuccessResult<List<RoleOptionDto>>.Create(roles, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> CheckNationalId([FromBody] ApiResult<NationalIdCheckDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var nationalId = input?.Data?.NationalId?.Trim();
            if (string.IsNullOrWhiteSpace(nationalId))
                return ApiSuccessResult<object>.Create(new { exists = false }, title: "موفق");

            var exists = await _service.NationalIdExistsAsync(nationalId);
            return ApiSuccessResult<object>.Create(new { exists }, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> CreateUser([FromBody] ApiResult<UserCreateDto>? input) =>
        TryApiAsync<UserCreateResultDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<UserCreateResultDto>.Create("اطلاعات نامعتبر است");

            if (string.IsNullOrWhiteSpace(dto.FirstName) || string.IsNullOrWhiteSpace(dto.LastName))
                return ApiFailedResult<UserCreateResultDto>.Create("نام و نام خانوادگی الزامی است");

            if (string.IsNullOrWhiteSpace(dto.Mobile))
                return ApiFailedResult<UserCreateResultDto>.Create("شماره موبایل الزامی است");

            if (string.IsNullOrWhiteSpace(dto.NationalId))
                return ApiFailedResult<UserCreateResultDto>.Create("کد ملی الزامی است");

            if (dto.RoleId <= 0)
                return ApiFailedResult<UserCreateResultDto>.Create("انتخاب نقش الزامی است");

            var companyId = this.RequireCompanyId();

            try
            {
                var existingUser = await _service.NationalIdExistsAsync(dto.NationalId);
                if (!existingUser && string.IsNullOrWhiteSpace(dto.Password))
                    return ApiFailedResult<UserCreateResultDto>.Create("رمز عبور الزامی است");

                var created = await _service.CreateAsync(dto, companyId);
                var message = created.AlreadyInCompany
                    ? "این کاربر قبلاً در این شرکت عضو است"
                    : created.NationalIdAlreadyInSystem
                        ? "کاربر به شرکت اضافه شد"
                        : "کاربر با موفقیت ثبت شد";

                return ApiSuccessResult<UserCreateResultDto>.Create(created, title: "موفق", message: message);
            }
            catch (Exception ex)
            {
                return ApiFailedResult<UserCreateResultDto>.Create(ex.Message);
            }
        });
}
