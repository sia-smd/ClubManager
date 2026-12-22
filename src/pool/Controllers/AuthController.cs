using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos;
using pool.Services;

namespace pool.Controllers;

public class AuthController : BaseController
{
    private readonly AuthService _authService;

    public AuthController(AuthService authService)
    {
        _authService = authService;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    public Task<IActionResult> Login([FromBody] ApiResult<LoginRequestDto> input) =>
        TryApiAsync<LoginResult>(async () =>
        {
            var request = input?.Data;
            if (request is null ||
                string.IsNullOrWhiteSpace(request.Username) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return ApiFailedResult<LoginResult>.Create("نام کاربری و رمز عبور الزامی است");
            }

            var attempt = await _authService.LoginAsync(request.Username, request.Password);
            if (!attempt.Success || attempt.Result is null)
                return ApiFailedResult<LoginResult>.Create(
                    attempt.ErrorMessage ?? "نام کاربری یا رمز عبور اشتباه است");

            var result = attempt.Result;
            var message = result.RequiresCompanySelection
                ? "لطفاً شرکت مورد نظر را انتخاب کنید"
                : "ورود با موفقیت انجام شد";

            return ApiSuccessResult<LoginResult>.Create(
                result,
                title: "موفق",
                message: message);
        });

    [AllowAnonymous]
    [HttpPost]
    public Task<IActionResult> SelectCompany([FromBody] ApiResult<SelectCompanyRequestDto>? input) =>
        TryApiAsync<LoginResult>(async () =>
        {
            var companyId = input?.Data?.CompanyId ?? 0;
            if (companyId <= 0)
                return ApiFailedResult<LoginResult>.Create("شرکت انتخاب‌شده معتبر نیست");

            var result = await _authService.CompleteLoginWithCompanyAsync(companyId);
            if (result is null)
                return ApiFailedResult<LoginResult>.Create("انتخاب شرکت نامعتبر است یا نشست ورود منقضی شده است");

            return ApiSuccessResult<LoginResult>.Create(
                result,
                title: "موفق",
                message: "ورود با موفقیت انجام شد");
        });

    [HttpPost]
    [Authorize]
    public Task<IActionResult> MyCompanies() =>
        TryApiAsync<List<LoginCompanyOptionDto>>(async () =>
        {
            var userId = this.GetUserId();
            if (userId is null or <= 0)
                return ApiFailedResult<List<LoginCompanyOptionDto>>.Create("کاربر نامعتبر است");

            var list = await _authService.GetSwitchableCompaniesAsync(userId.Value);
            return ApiSuccessResult<List<LoginCompanyOptionDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    [Authorize]
    public Task<IActionResult> SwitchCompany([FromBody] ApiResult<SelectCompanyRequestDto>? input) =>
        TryApiAsync<LoginResult>(async () =>
        {
            var userId = this.GetUserId();
            var companyId = input?.Data?.CompanyId ?? 0;
            if (userId is null or <= 0 || companyId <= 0)
                return ApiFailedResult<LoginResult>.Create("اطلاعات نامعتبر است");

            var result = await _authService.SwitchCompanyAsync(userId.Value, companyId);
            if (result is null)
                return ApiFailedResult<LoginResult>.Create("دسترسی به این باشگاه ندارید");

            return ApiSuccessResult<LoginResult>.Create(
                result,
                title: "موفق",
                message: "باشگاه فعال تغییر کرد");
        });

    [HttpPost]
    [Authorize]
    public Task<IActionResult> Logout([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<object>(async () =>
        {
            await _authService.LogoutAsync();
            return ApiSuccessResult<object>.Create(new { }, title: "موفق", message: "خروج انجام شد");
        });

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
