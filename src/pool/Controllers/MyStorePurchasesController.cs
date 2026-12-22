using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[RequirePermission(AppPermissions.ViewOwnClasses)]
public class MyStorePurchasesController : BaseController
{
    private readonly CreditService _service;

    public MyStorePurchasesController(CreditService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List() =>
        TryApiAsync<List<MyStorePurchaseListItemDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();
            var list = await _service.GetMyStorePurchasesAsync(userId, companyId);
            return ApiSuccessResult<List<MyStorePurchaseListItemDto>>.Create(list, title: "موفق");
        });
}
