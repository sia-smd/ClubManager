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
    public IActionResult Index() => TryView(() => View("Create"));

    [HttpGet]
    public IActionResult Create() => RedirectToAction(nameof(Index));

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
            var mobile = input?.Data?.Mobile?.Trim();
            var excludeUserId = input?.Data?.ExcludeUserId;
            var companyId = this.RequireCompanyId();

            var lookup = await _service.LookupForClubAsync(nationalId, mobile, companyId, excludeUserId);
            return ApiSuccessResult<object>.Create(new
            {
                exists = lookup.Found,
                user = lookup.Found ? new
                {
                    userId = lookup.UserId,
                    firstName = lookup.FirstName,
                    lastName = lookup.LastName,
                    mobile = lookup.Mobile,
                    nationalId = lookup.NationalId,
                    alreadyInCompany = lookup.AlreadyInCompany,
                    clubRoleId = lookup.ClubRoleId,
                    clubRoleName = lookup.ClubRoleName,
                    isSystemSuperAdmin = lookup.IsSystemSuperAdmin
                } : null
            }, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> CreateUser([FromBody] ApiResult<UserCreateDto>? input) =>
        TryApiAsync<UserCreateResultDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<UserCreateResultDto>.Create("اطلاعات نامعتبر است");

            if (string.IsNullOrWhiteSpace(dto.Mobile))
                return ApiFailedResult<UserCreateResultDto>.Create("شماره موبایل الزامی است");

            if (dto.RoleId <= 0)
                return ApiFailedResult<UserCreateResultDto>.Create("انتخاب نقش الزامی است");

            var companyId = this.RequireCompanyId();

            try
            {
                var lookup = await _service.LookupForClubAsync(dto.NationalId, dto.Mobile, companyId);
                if (lookup.Found)
                {
                    dto.FirstName = lookup.FirstName ?? dto.FirstName;
                    dto.LastName = lookup.LastName ?? dto.LastName;
                    dto.NationalId = lookup.NationalId ?? dto.NationalId ?? dto.Mobile;
                    dto.Mobile = lookup.Mobile ?? dto.Mobile;
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(dto.FirstName) || string.IsNullOrWhiteSpace(dto.LastName))
                        return ApiFailedResult<UserCreateResultDto>.Create("نام و نام خانوادگی الزامی است");

                    if (string.IsNullOrWhiteSpace(dto.NationalId))
                        return ApiFailedResult<UserCreateResultDto>.Create("کد ملی الزامی است");

                    if (string.IsNullOrWhiteSpace(dto.Password))
                        return ApiFailedResult<UserCreateResultDto>.Create("رمز عبور الزامی است");
                }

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

    [HttpPost]
    public Task<IActionResult> UpdateUser([FromBody] ApiResult<UserUpdateDto>? input) =>
        TryApiAsync<UserListItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.UserId <= 0)
                return ApiFailedResult<UserListItemDto>.Create("اطلاعات نامعتبر است");

            if (string.IsNullOrWhiteSpace(dto.FirstName) || string.IsNullOrWhiteSpace(dto.LastName))
                return ApiFailedResult<UserListItemDto>.Create("نام و نام خانوادگی الزامی است");

            if (string.IsNullOrWhiteSpace(dto.Mobile))
                return ApiFailedResult<UserListItemDto>.Create("شماره موبایل الزامی است");

            if (string.IsNullOrWhiteSpace(dto.NationalId))
                return ApiFailedResult<UserListItemDto>.Create("کد ملی الزامی است");

            if (dto.RoleId <= 0)
                return ApiFailedResult<UserListItemDto>.Create("انتخاب نقش الزامی است");

            var companyId = this.RequireCompanyId();
            try
            {
                var updated = await _service.UpdateAsync(dto, companyId);
                return ApiSuccessResult<UserListItemDto>.Create(updated, title: "موفق", message: "کاربر ویرایش شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<UserListItemDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> DeleteUser([FromBody] ApiResult<UserDeleteDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var userId = input?.Data?.UserId ?? 0;
            if (userId <= 0)
                return ApiFailedResult<object>.Create("کاربر نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                await _service.DeleteAsync(userId, companyId);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "کاربر حذف شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> SetActive([FromBody] ApiResult<SetActiveDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0)
                return ApiFailedResult<object>.Create("کاربر نامعتبر است");

            var companyId = this.RequireCompanyId();
            try
            {
                await _service.SetActiveAsync(dto.Id, companyId, dto.IsActive);
                return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "وضعیت ذخیره شد");
            }
            catch (Exception ex)
            {
                return ApiFailedResult<object>.Create(ex.Message);
            }
        });
}
