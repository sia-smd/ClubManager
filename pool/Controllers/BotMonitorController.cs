using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Services;

namespace pool.Controllers;

[RequirePermission(AppPermissions.ManageUsers)]
public class BotMonitorController : BaseController
{
    private readonly SocialBotsClient _bots;
    private readonly CompanySubscriptionAccessor _subscription;

    public BotMonitorController(SocialBotsClient bots, CompanySubscriptionAccessor subscription)
    {
        _bots = bots;
        _subscription = subscription;
    }

    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(Telegram));

    [HttpGet]
    public IActionResult Telegram() => PlatformView(platform: 1, title: "تلگرام");

    [HttpGet]
    public IActionResult Bale() => PlatformView(platform: 2, title: "بله");

    private IActionResult PlatformView(int platform, string title)
    {
        if (!_subscription.HasBot)
            return RedirectToAction("Index", "Home");

        ViewData["SocialBotsConfigured"] = _bots.IsConfigured;
        ViewData["Platform"] = platform;
        ViewData["PlatformTitle"] = title;
        return TryView(() => View("Index"));
    }

    [HttpGet]
    public Task<IActionResult> Bots() =>
        TryApiAsync<object>(async () =>
        {
            EnsureBotSubscription();
            var data = await _bots.GetBotsAsync();
            return ApiSuccessResult<object>.Create(ToObject(data), title: "موفق");
        });

    [HttpGet]
    public Task<IActionResult> Summary(Guid? botId) =>
        TryApiAsync<object>(async () =>
        {
            EnsureBotSubscription();
            var data = await _bots.GetSummaryAsync(botId);
            return ApiSuccessResult<object>.Create(ToObject(data), title: "موفق");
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
            EnsureBotSubscription();
            var data = await _bots.GetActivityAsync(botId, type, page, pageSize, from, to, phone, q, linkedOnly);
            return ApiSuccessResult<object>.Create(ToObject(data), title: "موفق");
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
            EnsureBotSubscription();
            var data = await _bots.GetBotUsersAsync(botId, page, pageSize, phone, q, linkedOnly);
            return ApiSuccessResult<object>.Create(ToObject(data), title: "موفق");
        });

    private void EnsureBotSubscription()
    {
        if (!_subscription.HasBot)
            throw new UserFacingException("اشتراک ربات برای این باشگاه فعال نیست. از بخش اشتراک باشگاه خریداری کنید.");
    }

    private static object ToObject(System.Text.Json.JsonElement el) =>
        System.Text.Json.JsonSerializer.Deserialize<object>(el.GetRawText())!;
}
