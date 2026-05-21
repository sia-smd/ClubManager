using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;

namespace pool.Controllers;

[Authorize]
public class HomeController : BaseController
{
    public HomeController()
    {
    }

    [HttpGet]
    public IActionResult Index() =>
        TryView(() =>
        {
            var role = User.FindFirst("UserRole")?.Value ?? "Member";
            var displayName = User.FindFirst("DisplayName")?.Value ?? User.Identity?.Name ?? "کاربر";

            ViewData["RoleName"] = role;
            ViewData["DisplayName"] = displayName;
            ViewData["IsAdmin"] = AdminClaims.IsAdmin(User);

            if (AdminClaims.IsAdmin(User))
                return View("IndexAdmin");

            return View("IndexStaff");
        });

    [HttpGet]
    public IActionResult Reports() =>
        TryView(() =>
        {
            ViewData["RoleName"] = User.FindFirst("UserRole")?.Value ?? "Member";
            return View();
        });

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();

    [HttpGet]
    public Task<IActionResult> DashboardInfo() =>
        TryApiAsync(() =>
        {
            var role = User.FindFirst("UserRole")?.Value ?? "Member";
            var displayName = User.FindFirst("DisplayName")?.Value ?? User.Identity?.Name ?? "کاربر";

            var data = new
            {
                RoleName = role,
                DisplayName = displayName,
                IsAdmin = AdminClaims.IsAdmin(User)
            };

            return Task.FromResult<ApiResult<object>>(
                ApiSuccessResult<object>.Create(data, title: "موفق", message: ""));
        });
}
