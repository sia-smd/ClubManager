using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize]
[RequirePermission(AppPermissions.ManageBotRequests)]
public class BotRequestController : BaseController
{
    private readonly CompanyBotSetupService _botSetup;

    public BotRequestController(CompanyBotSetupService botSetup)
    {
        _botSetup = botSetup;
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<BotRequestListFilterDto>? input = null) =>
        TryApiAsync<object>(async () =>
        {
            var pendingOnly = input?.Data?.PendingOnly == true;
            var list = await _botSetup.ListCustomRequestsAsync(pendingOnly);
            return ApiSuccessResult<object>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Fulfill([FromBody] ApiResult<BotCustomFulfillRequestDto>? input) =>
        TryApiAsync<CompanyBotSetupDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.CompanyId <= 0)
                return ApiFailedResult<CompanyBotSetupDto>.Create("اطلاعات نامعتبر است");

            var adminId = this.RequireUserId();
            try
            {
                var status = await _botSetup.FulfillCustomAsync(dto, adminId);
                return ApiSuccessResult<CompanyBotSetupDto>.Create(status, title: "موفق", message: "ربات اختصاصی فعال شد.");
            }
            catch (InvalidOperationException ex)
            {
                return ApiFailedResult<CompanyBotSetupDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> Reject([FromBody] ApiResult<BotCustomRejectRequestDto>? input) =>
        TryApiAsync<CompanyBotSetupDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.CompanyId <= 0)
                return ApiFailedResult<CompanyBotSetupDto>.Create("اطلاعات نامعتبر است");

            var adminId = this.RequireUserId();
            try
            {
                var status = await _botSetup.RejectCustomAsync(dto, adminId);
                return ApiSuccessResult<CompanyBotSetupDto>.Create(status, title: "موفق", message: "درخواست رد شد.");
            }
            catch (InvalidOperationException ex)
            {
                return ApiFailedResult<CompanyBotSetupDto>.Create(ex.Message);
            }
        });
}

public class BotRequestListFilterDto
{
    public bool PendingOnly { get; set; } = true;
}
