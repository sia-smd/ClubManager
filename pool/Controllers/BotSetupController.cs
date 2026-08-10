using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

/// <summary>مسیر قدیمی /BotSetup → صفحه جدید سه‌حالته.</summary>
[Authorize]
public class BotSetupController : BaseController
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction("BotToken", "Subscription");

    [HttpPost]
    public IActionResult List() => RedirectToAction("BotTokenList", "Subscription");

    [HttpPost]
    public IActionResult Register() => RedirectToAction("BotTokenRegister", "Subscription");
}
