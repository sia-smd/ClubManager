using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Services;
using SocialBots.Infrastructure.Abstractions;

namespace pool.Controllers;

[RequirePermission(AppPermissions.ManageUsers)]
public class BotMonitorController : BaseController
{
    private readonly ISocialBotsApp _bots;
    private readonly CompanySubscriptionAccessor _subscription;
    private readonly CompanyBotSetupService _botSetup;

    public BotMonitorController(
        ISocialBotsApp bots,
        CompanySubscriptionAccessor subscription,
        CompanyBotSetupService botSetup)
    {
        _bots = bots;
        _subscription = subscription;
        _botSetup = botSetup;
    }

    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(Telegram));

    [HttpGet]
    public Task<IActionResult> Telegram() => PlatformViewAsync(platform: 1, title: "تلگرام");

    [HttpGet]
    public Task<IActionResult> Bale() => PlatformViewAsync(platform: 2, title: "بله");

    private async Task<IActionResult> PlatformViewAsync(int platform, string title)
    {
        if (!_subscription.HasBot)
            return RedirectToAction("Index", "Home");

        var companyId = this.RequireCompanyId();
        var registered = await _botSetup.IsRegisteredAsync(companyId);
        if (!registered)
            return RedirectToAction("BotToken", "Subscription");

        ViewData["SocialBotsConfigured"] = _bots.IsConfigured;
        ViewData["Platform"] = platform;
        ViewData["PlatformTitle"] = title;
        return View("Index");
    }

    [HttpGet]
    public Task<IActionResult> Bots() =>
        TryApiAsync<object>(async () =>
        {
            await EnsureBotSubscriptionAsync();
            var companyId = this.RequireCompanyId();
            var (ids, _, _) = await _botSetup.ResolveSendTargetAsync(companyId);
            var all = await _bots.GetBotsAsync();
            var data = all.Where(b => ids.Contains(b.Id)).ToList();
            return ApiSuccessResult<object>.Create(data, title: "موفق");
        });

    [HttpGet]
    public Task<IActionResult> Summary(Guid? botId) =>
        TryApiAsync<object>(async () =>
        {
            botId = await EnsureCompanyBotIdAsync(botId);
            var data = await _bots.GetActivitySummaryAsync(botId);
            return ApiSuccessResult<object>.Create(data, title: "موفق");
        });

    [HttpGet]
    public Task<IActionResult> Activity(
        Guid? botId,
        int? type,
        DateTime? from,
        DateTime? to,
        string? phone,
        string? q,
        bool? linkedOnly,
        int page = 1,
        int pageSize = 50) =>
        TryApiAsync<object>(async () =>
        {
            botId = await EnsureCompanyBotIdAsync(botId);
            var data = await _bots.GetActivityAsync(botId, type, from, to, phone, q, linkedOnly, page, pageSize);
            return ApiSuccessResult<object>.Create(data, title: "موفق");
        });

    [HttpGet]
    public Task<IActionResult> Users(
        Guid botId,
        string? phone,
        string? q,
        bool? linkedOnly,
        int page = 1,
        int pageSize = 20) =>
        TryApiAsync<object>(async () =>
        {
            await EnsureCompanyBotIdAsync(botId);
            var data = await _bots.GetBotUsersAsync(botId, page, pageSize, phone, q, linkedOnly);
            return ApiSuccessResult<object>.Create(data, title: "موفق");
        });

    private async Task EnsureBotSubscriptionAsync()
    {
        if (!_subscription.HasBot)
            throw new UserFacingException("اشتراک ربات برای این باشگاه فعال نیست. از بخش اشتراک باشگاه خریداری کنید.");

        if (!_bots.IsConfigured)
            throw new UserFacingException(UserErrorMessages.Bot);

        var companyId = this.RequireCompanyId();
        if (!await _botSetup.IsRegisteredAsync(companyId))
            throw new UserFacingException("ربات این باشگاه هنوز راه‌اندازی نشده است.");
    }

    private async Task<Guid?> EnsureCompanyBotIdAsync(Guid? botId)
    {
        await EnsureBotSubscriptionAsync();
        var companyId = this.RequireCompanyId();
        var (ids, _, _) = await _botSetup.ResolveSendTargetAsync(companyId);
        if (ids.Count == 0)
            throw new UserFacingException("ربات این باشگاه هنوز راه‌اندازی نشده است.");

        if (botId is Guid id)
        {
            if (!ids.Contains(id))
                throw new UserFacingException("دسترسی به این ربات مجاز نیست.");
            return id;
        }

        return ids[0];
    }
}
