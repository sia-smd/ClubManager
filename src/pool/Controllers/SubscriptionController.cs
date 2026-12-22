using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;
using pool.Services;
using SocialBots.Core.Enums;
using SocialBots.Infrastructure.Abstractions;

namespace pool.Controllers;

[Authorize]
public class SubscriptionController : BaseController
{
    private readonly CompanySubscriptionService _subscriptionService;
    private readonly SubscriptionCatalogService _catalogService;
    private readonly UserService _userService;
    private readonly ClubNotifyService _notifyService;
    private readonly ISocialBotsApp _bots;
    private readonly CompanySubscriptionAccessor _subscriptionAccessor;
    private readonly CompanyBotSetupService _botSetup;

    public SubscriptionController(
        CompanySubscriptionService subscriptionService,
        SubscriptionCatalogService catalogService,
        UserService userService,
        ClubNotifyService notifyService,
        ISocialBotsApp bots,
        CompanySubscriptionAccessor subscriptionAccessor,
        CompanyBotSetupService botSetup)
    {
        _subscriptionService = subscriptionService;
        _catalogService = catalogService;
        _userService = userService;
        _notifyService = notifyService;
        _bots = bots;
        _subscriptionAccessor = subscriptionAccessor;
        _botSetup = botSetup;
    }

    [RequirePermission(AppPermissions.ManageSubscription)]
    [HttpGet]
    public async Task<IActionResult> Index([FromServices] CompanySubscriptionService subscriptionService)
    {
        var companyId = this.GetCompanyId();
        if (companyId is > 0)
        {
            var active = await subscriptionService.HasActiveMembershipAsync(companyId.Value);
            ViewData["MembershipActive"] = active;
        }
        return View();
    }

    /// <summary>ثبت / راه‌اندازی ربات — سه حالت: توکن خودی، سامانه، درخواست اختصاصی.</summary>
    [HttpGet]
    public async Task<IActionResult> BotToken()
    {
        if (!User.HasPermission(AppPermissions.ManageSubscription) &&
            !User.HasPermission(AppPermissions.ManageUsers))
            return RedirectToAction("AccessDenied", "Auth");

        if (!_subscriptionAccessor.HasBot)
            return RedirectToAction(nameof(Index));

        var companyId = this.RequireCompanyId();
        var status = await _botSetup.GetStatusAsync(companyId);
        _subscriptionAccessor.SetBotRegistered(status.IsRegistered);
        ViewData["SocialBotsConfigured"] = _bots.IsConfigured;
        ViewData["HasBotRegistered"] = status.IsRegistered;
        ViewData["BotSetupStatus"] = status;
        return TryView(() => View());
    }

    [HttpPost]
    public Task<IActionResult> BotTokenStatus([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<CompanyBotSetupDto>(async () =>
        {
            EnsureBotTokenAccess();
            var companyId = this.RequireCompanyId();
            var status = await _botSetup.GetStatusAsync(companyId);
            return ApiSuccessResult<CompanyBotSetupDto>.Create(status, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> BotTokenList([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<object>(async () =>
        {
            EnsureBotTokenAccess();
            var companyId = this.RequireCompanyId();
            var bots = await _notifyService.GetBotChannelsAsync(companyId);
            var data = bots.Select(b => new
            {
                b.Id,
                b.Name,
                b.Platform,
                PlatformName = b.Platform == 1 ? "تلگرام" : b.Platform == 2 ? "بله" : "نامشخص",
                b.Username,
                IsActive = true,
                CreatedAt = (DateTime?)null
            });
            return ApiSuccessResult<object>.Create(data, title: "موفق");
        });

    [HttpPost]
    public Task<IActionResult> BotTokenRegister([FromBody] ApiResult<CompanyBotOwnTokenRequestDto>? input) =>
        TryApiAsync<CompanyBotSetupDto>(async () =>
        {
            EnsureBotTokenAccess();
            if (!_bots.IsConfigured)
                throw new UserFacingException(UserErrorMessages.Bot);

            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<CompanyBotSetupDto>.Create("اطلاعات نامعتبر است");

            try
            {
                var status = await _botSetup.ActivateOwnTokenAsync(this.RequireCompanyId(), dto);
                return ApiSuccessResult<CompanyBotSetupDto>.Create(status, title: "موفق", message: "توکن ربات با موفقیت ثبت شد.");
            }
            catch (InvalidOperationException ex)
            {
                return ApiFailedResult<CompanyBotSetupDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> BotTokenUseSystem([FromBody] ApiResult<SystemBotActivateRequestDto>? input = null) =>
        TryApiAsync<CompanyBotSetupDto>(async () =>
        {
            EnsureBotTokenAccess();
            try
            {
                var status = await _botSetup.ActivateSystemBotAsync(
                    this.RequireCompanyId(),
                    input?.Data?.SystemBotSettingId);
                return ApiSuccessResult<CompanyBotSetupDto>.Create(status, title: "موفق", message: "ربات سامانه برای این باشگاه فعال شد.");
            }
            catch (InvalidOperationException ex)
            {
                return ApiFailedResult<CompanyBotSetupDto>.Create(ex.Message);
            }
        });

    [HttpPost]
    public Task<IActionResult> BotTokenRequestCustom([FromBody] ApiResult<CompanyBotCustomRequestDto>? input) =>
        TryApiAsync<CompanyBotSetupDto>(async () =>
        {
            EnsureBotTokenAccess();
            var dto = input?.Data ?? new CompanyBotCustomRequestDto();
            try
            {
                var status = await _botSetup.RequestCustomBotAsync(this.RequireCompanyId(), dto);
                return ApiSuccessResult<CompanyBotSetupDto>.Create(status, title: "موفق", message: "درخواست ربات اختصاصی ثبت شد.");
            }
            catch (InvalidOperationException ex)
            {
                return ApiFailedResult<CompanyBotSetupDto>.Create(ex.Message);
            }
        });

    private void EnsureBotTokenAccess()
    {
        if (!User.HasPermission(AppPermissions.ManageSubscription) &&
            !User.HasPermission(AppPermissions.ManageUsers))
            throw new UserFacingException("دسترسی به ثبت توکن ربات ندارید.");

        if (!_subscriptionAccessor.HasBot)
            throw new UserFacingException("ابتدا اشتراک ربات را از بخش اشتراک باشگاه خریداری کنید.");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult StaffExpired() => View();

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpGet]
    public IActionResult Catalog() => View();

    [RequirePermission(AppPermissions.ManageSubscription)]
    [HttpPost]
    public Task<IActionResult> Status([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<CompanySubscriptionStatusDto>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var status = await _subscriptionService.GetStatusAsync(companyId);
            return ApiSuccessResult<CompanySubscriptionStatusDto>.Create(status, title: "موفق");
        });

    [RequirePermission(AppPermissions.ManageSubscription)]
    [HttpPost]
    public Task<IActionResult> PurchaseItem([FromBody] ApiResult<SubscriptionPurchaseRequestDto>? input) =>
        TryApiAsync<SubscriptionPurchaseResultDto>(async () =>
        {
            var catalogItemId = input?.Data?.CatalogItemId ?? 0;
            if (catalogItemId <= 0)
                return ApiFailedResult<SubscriptionPurchaseResultDto>.Create("آیتم اشتراک نامعتبر است");

            var companyId = this.RequireCompanyId();
            var userId = this.GetUserId();
            var result = await _subscriptionService.PurchaseCatalogItemAsync(companyId, catalogItemId, userId);
            return result.Success
                ? ApiSuccessResult<SubscriptionPurchaseResultDto>.Create(result, title: "موفق", message: result.Message)
                : ApiFailedResult<SubscriptionPurchaseResultDto>.Create(result.Message);
        });

    [RequirePermission(AppPermissions.ManageSubscription)]
    [HttpPost]
    public Task<IActionResult> PurchasePackage([FromBody] ApiResult<SubscriptionPurchaseRequestDto>? input) =>
        TryApiAsync<SubscriptionPurchaseResultDto>(async () =>
        {
            var packageId = input?.Data?.PackageId ?? 0;
            if (packageId <= 0)
                return ApiFailedResult<SubscriptionPurchaseResultDto>.Create("بسته اشتراک نامعتبر است");

            var companyId = this.RequireCompanyId();
            var userId = this.GetUserId();
            var result = await _subscriptionService.PurchasePackageAsync(companyId, packageId, userId);
            return result.Success
                ? ApiSuccessResult<SubscriptionPurchaseResultDto>.Create(result, title: "موفق", message: result.Message)
                : ApiFailedResult<SubscriptionPurchaseResultDto>.Create(result.Message);
        });

    [RequirePermission(AppPermissions.SendSms)]
    [HttpPost]
    public Task<IActionResult> SmsRecipients([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<List<SmsRecipientDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _userService.GetSmsRecipientsAsync(companyId);
            return ApiSuccessResult<List<SmsRecipientDto>>.Create(list, title: "موفق");
        });

    [RequirePermission(AppPermissions.SendSms)]
    [HttpPost]
    public Task<IActionResult> SmsSearch([FromBody] ApiResult<SmsSearchRequestDto>? input) =>
        TryApiAsync<List<SmsRecipientDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var query = input?.Data?.Query;
            var limit = input?.Data?.Limit ?? 12;
            var list = await _userService.SearchSmsRecipientsAsync(companyId, query, limit);
            return ApiSuccessResult<List<SmsRecipientDto>>.Create(list, title: "موفق");
        });

    [RequirePermission(AppPermissions.SendSms)]
    [HttpPost]
    public Task<IActionResult> NotifyChannels([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<object>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var hasBot = await _subscriptionService.HasBotAsync(companyId);
            var bots = hasBot
                ? await _notifyService.GetBotChannelsAsync(companyId)
                : [];
            var botRegistered = hasBot && await _botSetup.IsRegisteredAsync(companyId);
            return ApiSuccessResult<object>.Create(new
            {
                hasBot,
                botRegistered,
                socialBotsConfigured = _notifyService.IsSocialBotsConfigured,
                bots
            }, title: "موفق");
        });

    [RequirePermission(AppPermissions.SendSms)]
    [HttpPost]
    public Task<IActionResult> SendSms([FromBody] ApiResult<SendSmsRequestDto>? input) =>
        TryApiAsync<SendSmsResultDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.MessageBody))
                return ApiFailedResult<SendSmsResultDto>.Create("متن پیام الزامی است");

            var hasUsers = dto.UserIds is { Count: > 0 };
            if (!hasUsers)
                return ApiFailedResult<SendSmsResultDto>.Create("حداقل یک گیرنده انتخاب کنید");

            // پیش‌فرض قدیمی: اگر هیچ کانالی نیامده، فقط پیامک
            if (!dto.ChannelSms && !dto.ChannelBale)
                dto.ChannelSms = true;

            var companyId = this.RequireCompanyId();
            var userId = this.GetUserId();
            var result = await _notifyService.SendAsync(companyId, dto, userId);
            if (!result.Success)
                return ApiFailedResult<SendSmsResultDto>.Create(result.Message);

            return ApiSuccessResult<SendSmsResultDto>.Create(result, title: "موفق", message: result.Message);
        });

    [RequirePermission(AppPermissions.SendSms)]
    [HttpPost]
    public Task<IActionResult> SmsClasses([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<List<SmsClassOptionDto>>(async () =>
        {
            var companyId = this.RequireCompanyId();
            var list = await _userService.GetSmsClassesAsync(companyId);
            return ApiSuccessResult<List<SmsClassOptionDto>>.Create(list, title: "موفق");
        });

    [RequirePermission(AppPermissions.SendSms)]
    [HttpPost]
    public Task<IActionResult> SmsClassRecipients([FromBody] ApiResult<SmsClassRecipientsRequestDto>? input) =>
        TryApiAsync<List<SmsRecipientDto>>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.CompanyServiceId <= 0)
                return ApiFailedResult<List<SmsRecipientDto>>.Create("شناسه کلاس نامعتبر است");

            var companyId = this.RequireCompanyId();
            var list = await _userService.GetClassSmsRecipientsAsync(companyId, dto.CompanyServiceId);
            return ApiSuccessResult<List<SmsRecipientDto>>.Create(list, title: "موفق");
        });

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpPost]
    public Task<IActionResult> BasePricing([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<SubscriptionBasePricingDto>(async () =>
        {
            var pricing = await _catalogService.GetBasePricingAsync();
            return ApiSuccessResult<SubscriptionBasePricingDto>.Create(pricing, title: "موفق");
        });

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpPost]
    public Task<IActionResult> SaveBasePricing([FromBody] ApiResult<SubscriptionBasePricingSaveDto>? input) =>
        TryApiAsync<SubscriptionBasePricingDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null)
                return ApiFailedResult<SubscriptionBasePricingDto>.Create("اطلاعات نامعتبر است");

            var saved = await _catalogService.SaveBasePricingAsync(dto);
            return ApiSuccessResult<SubscriptionBasePricingDto>.Create(saved, title: "موفق", message: "قیمت‌های پایه ذخیره شد");
        });

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpPost]
    public Task<IActionResult> CatalogList([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<List<SubscriptionCatalogItemDto>>(async () =>
        {
            var list = await _catalogService.GetCatalogItemsAsync();
            return ApiSuccessResult<List<SubscriptionCatalogItemDto>>.Create(list, title: "موفق");
        });

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpPost]
    public Task<IActionResult> SaveCatalogItem([FromBody] ApiResult<SubscriptionCatalogItemSaveDto>? input) =>
        TryApiAsync<SubscriptionCatalogItemDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.Name))
                return ApiFailedResult<SubscriptionCatalogItemDto>.Create("نام آیتم الزامی است");

            var saved = await _catalogService.SaveCatalogItemAsync(dto);
            return ApiSuccessResult<SubscriptionCatalogItemDto>.Create(saved, title: "موفق", message: "ذخیره شد");
        });

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpPost]
    public Task<IActionResult> DeleteCatalogItem([FromBody] ApiResult<IdRequestDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var id = input?.Data?.Id ?? 0;
            if (id <= 0)
                return ApiFailedResult<object>.Create("شناسه نامعتبر است");

            await _catalogService.DeleteCatalogItemAsync(id);
            return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "حذف شد");
        });

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpPost]
    public Task<IActionResult> SetCatalogItemActive([FromBody] ApiResult<SetActiveDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0)
                return ApiFailedResult<object>.Create("شناسه نامعتبر است");

            await _catalogService.SetCatalogItemActiveAsync(dto.Id, dto.IsActive);
            return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "وضعیت ذخیره شد");
        });

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpPost]
    public Task<IActionResult> PackageList([FromBody] ApiResult<object>? input = null) =>
        TryApiAsync<List<SubscriptionPackageDto>>(async () =>
        {
            var list = await _catalogService.GetPackagesAsync();
            return ApiSuccessResult<List<SubscriptionPackageDto>>.Create(list, title: "موفق");
        });

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpPost]
    public Task<IActionResult> SavePackage([FromBody] ApiResult<SubscriptionPackageSaveDto>? input) =>
        TryApiAsync<SubscriptionPackageDto>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || string.IsNullOrWhiteSpace(dto.Name))
                return ApiFailedResult<SubscriptionPackageDto>.Create("نام بسته الزامی است");

            var saved = await _catalogService.SavePackageAsync(dto);
            return ApiSuccessResult<SubscriptionPackageDto>.Create(saved, title: "موفق", message: "ذخیره شد");
        });

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpPost]
    public Task<IActionResult> DeletePackage([FromBody] ApiResult<IdRequestDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var id = input?.Data?.Id ?? 0;
            if (id <= 0)
                return ApiFailedResult<object>.Create("شناسه نامعتبر است");

            await _catalogService.DeletePackageAsync(id);
            return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "حذف شد");
        });

    [RequirePermission(AppPermissions.ManageSubscriptionCatalog)]
    [HttpPost]
    public Task<IActionResult> SetPackageActive([FromBody] ApiResult<SetActiveDto>? input) =>
        TryApiAsync<object>(async () =>
        {
            var dto = input?.Data;
            if (dto is null || dto.Id <= 0)
                return ApiFailedResult<object>.Create("شناسه نامعتبر است");

            await _catalogService.SetPackageActiveAsync(dto.Id, dto.IsActive);
            return ApiSuccessResult<object>.Create(new { ok = true }, title: "موفق", message: "وضعیت ذخیره شد");
        });
}

public class BotTokenRegisterDto
{
    public string Name { get; set; } = "";
    public int Platform { get; set; }
    public string Token { get; set; } = "";
    public string? Username { get; set; }
}

public class IdRequestDto
{
    public int Id { get; set; }
}
