using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Services;
using pool.Services.Chat;

namespace pool.Controllers;

[Authorize]
public class ChatController : BaseController
{
    private readonly PoolManagerContext _db;
    private readonly ChatIntegrationService _chat;
    private readonly ChatClubProvisioningService _chatProvisioning;
    private readonly ChatApiClient _chatApi;
    private readonly CompanySubscriptionAccessor _subscription;

    public ChatController(
        PoolManagerContext db,
        ChatIntegrationService chat,
        ChatClubProvisioningService chatProvisioning,
        ChatApiClient chatApi,
        CompanySubscriptionAccessor subscription)
    {
        _db = db;
        _chat = chat;
        _chatProvisioning = chatProvisioning;
        _chatApi = chatApi;
        _subscription = subscription;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        if (!_chat.IsEnabled)
        {
            ViewBag.ChatDisabled = true;
            return View();
        }

        if (!_subscription.HasChat)
        {
            ViewBag.ChatNoSubscription = true;
            return View();
        }

        if (!await _chatApi.IsReachableAsync(ct))
        {
            ViewBag.ChatUnreachable = true;
            ViewBag.ChatBaseUrl = _chat.GetBaseUrl();
            return View();
        }

        var userId = this.RequireUserId();
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return RedirectToAction("Login", "Auth");

        var session = await _chat.CreateUserSessionAsync(user, ct);
        if (session is null || string.IsNullOrWhiteSpace(session.Token))
        {
            ViewBag.ChatSessionFailed = true;
            ViewBag.ChatBaseUrl = _chat.GetBaseUrl();
            return View();
        }

        ViewBag.EmbedUrl = _chat.BuildEmbedUrl(session.Token);
        ViewBag.ChatBaseUrl = _chat.GetBaseUrl();
        return View();
    }

    [HttpPost]
    [RequirePermission(AppPermissions.ProvisionChat)]
    public async Task<IActionResult> BackfillCompanyChat(CancellationToken ct)
    {
        if (!_chat.IsEnabled)
            return Json(new { ok = false, message = "چت غیرفعال است" });

        var companyId = this.RequireCompanyId();
        var result = await _chatProvisioning.ProvisionCompanyAsync(companyId, ct);
        return Json(new { ok = true, result });
    }

    [HttpPost]
    [RequirePermission(AppPermissions.ProvisionChat)]
    public async Task<IActionResult> SyncExistingCompanyChannels(CancellationToken ct)
    {
        if (!_chat.IsEnabled)
            return Json(new { ok = false, message = "چت غیرفعال است" });

        var created = await _chat.SyncExistingCompanyChannelsAsync(ct);
        return Json(new
        {
            ok = true,
            created
        });
    }
}
