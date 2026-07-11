using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Services;

namespace pool.Controllers;

[Authorize]
public class HomeController : BaseController
{
    private readonly CompanySubscriptionAccessor _subscription;

    public HomeController(CompanySubscriptionAccessor subscription)
    {
        _subscription = subscription;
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
            ViewData["IsOrdinaryMember"] = RoleAccessHelper.IsOrdinaryMember(User);
            ViewData["HasChat"] = _subscription.HasChat;

            if (AdminClaims.IsSuperAdmin(User))
                return View("IndexSuperAdmin");

            if (AdminClaims.IsAdmin(User))
                return View("IndexAdmin");

            if (RoleAccessHelper.IsOrdinaryMember(User))
                return View("IndexMember");

            return View("IndexStaff");
        });

    [HttpGet]
    [Authorize(Policy = "StaffOnly")]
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
