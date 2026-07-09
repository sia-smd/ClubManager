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
            var role = User.GetUserRole() ?? "Member";
            var roleFarsi = User.GetUserRoleFarsi();
            var displayName = User.GetDisplayName() ?? "کاربر";

            ViewData["RoleName"] = role;
            ViewData["RoleFarsiName"] = roleFarsi;
            ViewData["DisplayName"] = displayName;
            ViewData["IsAdmin"] = AdminClaims.IsAdmin(User);
            ViewData["IsSuperAdmin"] = AdminClaims.IsSuperAdmin(User);

            if (AdminClaims.IsSuperAdmin(User))
                return View("IndexSuperAdmin");

            if (AdminClaims.IsAdmin(User))
                return View("IndexAdmin");

            return View("IndexStaff");
        });

    [HttpGet]
    public IActionResult Reports() =>
        TryView(() =>
        {
            ViewData["RoleName"] = User.GetUserRole() ?? "Member";
            ViewData["RoleFarsiName"] = User.GetUserRoleFarsi();
            return View();
        });

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();

    [HttpGet]
    public Task<IActionResult> DashboardInfo() =>
        TryApiAsync(() =>
        {
            var role = User.GetUserRole() ?? "Member";
            var displayName = User.GetDisplayName() ?? "کاربر";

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
