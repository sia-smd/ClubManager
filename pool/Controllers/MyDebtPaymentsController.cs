using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[RequirePermission(AppPermissions.ViewOwnClasses)]
public class MyDebtPaymentsController : BaseController
{
    private readonly DebtPaymentService _service;

    public MyDebtPaymentsController(DebtPaymentService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Index() => TryView(() => View());

    [HttpPost]
    public Task<IActionResult> List() =>
        TryApiAsync<List<MyDebtPaymentListItemDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var userId = this.RequireUserId();
            var list = await _service.GetMyListAsync(userId, companyId);
            return ApiSuccessResult<List<MyDebtPaymentListItemDto>>.Create(list, title: "موفق");
        });
}
