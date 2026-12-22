using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;

namespace pool.Controllers;

[RequirePermission(AppPermissions.ManageClassStudents)]
public class DebtorController : BaseController
{
    private readonly DebtorService _debtorService;
    private readonly CompanySubscriptionService _subscriptionService;
    private readonly ClubNotifyService _notifyService;
    private readonly PoolManagerContext _db;

    public DebtorController(
        DebtorService debtorService,
        CompanySubscriptionService subscriptionService,
        ClubNotifyService notifyService,
        PoolManagerContext db)
    {
        _debtorService = debtorService;
        _subscriptionService = subscriptionService;
        _notifyService = notifyService;
        _db = db;
    }

    [HttpGet]
    public IActionResult Index()
    {
        ViewData["CanSendSms"] = User.HasPermission(AppPermissions.SendSms);
        return TryView(() => View());
    }

    [HttpPost]
    public Task<IActionResult> List([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<object>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var canSendSms = User.HasPermission(AppPermissions.SendSms);
            var clubName = await GetClubNameAsync(companyId);
            var list = await _debtorService.GetDebtorsAsync(companyId);

            var smsBalance = 0;
            var bots = new List<BotChannelOptionDto>();
            var hasBot = false;
            var status = await _subscriptionService.GetStatusAsync(companyId);
            hasBot = status.HasBot;
            if (canSendSms)
                smsBalance = status.SmsBalance;
            // کانال ربات مستقل از موجودی پیامک است؛ همان ربات‌های مانیتور باید اینجا بیایند.
            if (hasBot)
                bots = await _notifyService.GetBotChannelsAsync(companyId);

            var sample = list.FirstOrDefault() ?? new DebtorListItemDto
            {
                FullName = "علی رضایی",
                TotalDebt = 1_500_000,
                PackagesSummary = "تکواندو: 1,500,000 ریال",
                Packages =
                [
                    new DebtorPackageDebtDto
                    {
                        UserCompanyServiceId = 1,
                        ServiceName = "تکواندو",
                        DebtAmount = 1_500_000
                    }
                ]
            };

            return ApiSuccessResult<object>.Create(new
            {
                debtors = list,
                smsBalance,
                canSendSms,
                hasBot,
                botRegistered = hasBot && bots.Count > 0,
                clubName,
                bots,
                socialBotsConfigured = _notifyService.IsSocialBotsConfigured,
                defaultPreview = DebtorService.BuildDefaultDebtMessage(sample, clubName)
            }, title: "موفق");
        });

    [RequirePermission(AppPermissions.SendSms)]
    [HttpPost]
    public Task<IActionResult> SendSms([FromBody] ApiResult<DebtorSendSmsRequestDto>? input) =>
        TryApiAsync<SendSmsResultDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<SendSmsResultDto>.Create("درخواست نامعتبر است");

            var companyId = this.RequireCompanyId();
            var clubName = await GetClubNameAsync(companyId);
            var result = await _debtorService.SendDebtorsSmsAsync(
                companyId,
                dto,
                this.GetUserId(),
                clubName);

            if (!result.Success)
                return ApiFailedResult<SendSmsResultDto>.Create(result.Message);

            return ApiSuccessResult<SendSmsResultDto>.Create(result, title: "موفق", message: result.Message);
        });

    private async Task<string?> GetClubNameAsync(int companyId) =>
        await _db.Companies.AsNoTracking()
            .Where(c => c.Id == companyId)
            .Select(c => c.CompanyName)
            .FirstOrDefaultAsync();
}
