using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace pool.Controllers;

[Authorize(Policy = "AdminOnly")]
public class SmsController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
