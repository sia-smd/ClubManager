using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;

namespace pool.Controllers;

[RequirePermission(AppPermissions.SendSms)]
public class SmsController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
