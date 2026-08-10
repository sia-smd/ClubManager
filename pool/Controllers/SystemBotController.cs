using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[Authorize]
[RequirePermission(AppPermissions.ManageBotRequests)]
public class SystemBotController : BaseController
{
    private readonly CompanyBotSetupService _botSetup;

    public SystemBotController(CompanyBotSetupService botSetup)
    {
        _botSetup = botSetup;
    }

    [HttpGet]
    public IActionResult Index() => View();

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<List<SystemBotSettingDto>>(async () =>
        {
            var list = await _botSetup.ListSystemBotSettingsAsync();
            return ApiSuccessResult<List<SystemBotSettingDto>>.Create(list, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Status([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<SystemBotSettingDto>(async () =>
        {
            var status = await _botSetup.GetSystemBotSettingAsync();
            return ApiSuccessResult<SystemBotSettingDto>.Create(status, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> Save([FromBody] ApiResult<SystemBotSaveRequestDto>? input) =>
        TryApiAsync<SystemBotSettingDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<SystemBotSettingDto>.Create("اطلاعات نامعتبر است");

            try
            {
                var status = await _botSetup.SaveSystemBotSettingAsync(dto, this.RequireUserId());
                return ApiSuccessResult<SystemBotSettingDto>.Create(
                    status,
                    title: "موفق",
                    message: status.IsConfigured
                        ? "ربات سامانه ذخیره و فعال شد."
                        : "توکن ذخیره شد (غیرفعال).");
            }
            catch (InvalidOperationException ex)
            {
                return ApiFailedResult<SystemBotSettingDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> SetEnabled([FromBody] ApiResult<SystemBotSetEnabledRequestDto>? input) =>
        TryApiAsync<SystemBotSettingDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0)
                return ApiFailedResult<SystemBotSettingDto>.Create("اطلاعات نامعتبر است");

            try
            {
                var status = await _botSetup.SetSystemBotEnabledAsync(dto.Id, dto.IsEnabled, this.RequireUserId());
                return ApiSuccessResult<SystemBotSettingDto>.Create(
                    status,
                    title: "موفق",
                    message: status.IsEnabled
                        ? "ربات برای باشگاه‌ها فعال شد."
                        : "ربات غیرفعال شد و دیگر به باشگاه‌ها نشان داده نمی‌شود.");
            }
            catch (InvalidOperationException ex)
            {
                return ApiFailedResult<SystemBotSettingDto>.Create(ex.Message);
            }
        });
}
