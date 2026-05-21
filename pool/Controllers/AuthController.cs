using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

            var result = await _authService.LoginAsync(request.Username, request.Password);
            if (result is null)
                return ApiFailedResult<LoginResult>.Create("نام کاربری یا رمز عبور اشتباه است");

            return ApiSuccessResult<LoginResult>.Create(
                result,
                title: "موفق",
                message: "ورود با موفقیت انجام شد");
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
