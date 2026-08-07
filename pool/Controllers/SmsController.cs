using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[RequirePermission(AppPermissions.SendSms)]
public class SmsController : BaseController
{
    private readonly CompanySubscriptionService _subscriptionService;

    public SmsController(CompanySubscriptionService subscriptionService)
    {
        _subscriptionService = subscriptionService;
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult History() => View();

    [HttpPost]
    public Task<IActionResult> HistoryList([FromBody] ApiResult<SmsHistoryFilterDto>? input) =>
        TryApiAsync<SmsHistoryResultDto>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var filter = input?.Data ?? new SmsHistoryFilterDto();
            var result = await _subscriptionService.GetSmsHistoryAsync(companyId, filter);
            return ApiSuccessResult<SmsHistoryResultDto>.Create(result, title: "موفق");
        });
}
