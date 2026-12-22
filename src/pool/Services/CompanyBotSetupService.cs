using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using pool.Configuration;
using pool.Models;
using pool.Models.Dtos.Admin;
using SocialBots.Core.Enums;
using SocialBots.Infrastructure.Abstractions;

namespace pool.Services;

public class CompanyBotSetupService
{
    public const string SystemExternalKey = "pool:system";

    private readonly PoolManagerContext _db;
    private readonly ISocialBotsApp _bots;
    private readonly SocialBotsOptions _options;

    public CompanyBotSetupService(
        PoolManagerContext db,
        ISocialBotsApp bots,
        IOptions<SocialBotsOptions> options)
    {
        _db = db;
        _bots = bots;
        _options = options.Value;
    }

    public static string CompanyExternalKey(int companyId) => $"pool:{companyId}";
    public static string SystemExternalKeyFor(int settingId) => $"{SystemExternalKey}:{settingId}";

    public async Task<bool> IsSystemBotAvailableAsync()
    {
        var any = await _db.SystemBotSettings.AsNoTracking()
            .AnyAsync(x => x.IsEnabled && x.Token != "");
        if (any) return true;

        // سازگاری با appsettings قدیمی وقتی هنوز ردیفی نیست
        var hasRows = await _db.SystemBotSettings.AsNoTracking().AnyAsync();
        if (hasRows) return false;
        return _options.SystemBot.Enabled && !string.IsNullOrWhiteSpace(_options.SystemBot.Token);
    }

    public async Task<List<SystemBotSettingDto>> ListSystemBotSettingsAsync()
    {
        var rows = await _db.SystemBotSettings.AsNoTracking()
            .OrderByDescending(x => x.IsEnabled)
            .ThenByDescending(x => x.UpdatedAt)
            .ThenByDescending(x => x.Id)
            .ToListAsync();

        if (rows.Count == 0
            && _options.SystemBot.Enabled
            && !string.IsNullOrWhiteSpace(_options.SystemBot.Token))
        {
            return
            [
                new SystemBotSettingDto
                {
                    Id = 0,
                    IsEnabled = true,
                    IsConfigured = true,
                    Platform = _options.SystemBot.Platform is 1 or 2 ? _options.SystemBot.Platform : 2,
                    Name = string.IsNullOrWhiteSpace(_options.SystemBot.Name) ? "ربات سامانه" : _options.SystemBot.Name,
                    Username = _options.SystemBot.Username,
                    HasToken = true,
                    TokenMasked = MaskToken(_options.SystemBot.Token)
                }
            ];
        }

        return rows.Select(MapSetting).ToList();
    }

    public async Task<List<SystemBotOptionDto>> ListActiveSystemBotOptionsAsync()
    {
        var rows = await _db.SystemBotSettings.AsNoTracking()
            .Where(x => x.IsEnabled && x.Token != "")
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new SystemBotOptionDto
            {
                Id = x.Id,
                Name = x.Name,
                Username = x.Username,
                Platform = x.Platform
            })
            .ToListAsync();

        if (rows.Count == 0)
        {
            var hasRows = await _db.SystemBotSettings.AsNoTracking().AnyAsync();
            if (!hasRows
                && _options.SystemBot.Enabled
                && !string.IsNullOrWhiteSpace(_options.SystemBot.Token))
            {
                return
                [
                    new SystemBotOptionDto
                    {
                        Id = 0,
                        Name = string.IsNullOrWhiteSpace(_options.SystemBot.Name) ? "ربات سامانه" : _options.SystemBot.Name!,
                        Username = _options.SystemBot.Username,
                        Platform = _options.SystemBot.Platform is 1 or 2 ? _options.SystemBot.Platform : 2
                    }
                ];
            }
        }

        return rows;
    }

    /// <summary>سازگاری با API قدیمی — اولین/اصلی را برمی‌گرداند.</summary>
    public async Task<SystemBotSettingDto> GetSystemBotSettingAsync()
    {
        var list = await ListSystemBotSettingsAsync();
        return list.FirstOrDefault() ?? new SystemBotSettingDto
        {
            IsEnabled = false,
            IsConfigured = false,
            Platform = 2,
            Name = "ربات سامانه",
            HasToken = false
        };
    }

    public async Task<SystemBotSettingDto> SaveSystemBotSettingAsync(SystemBotSaveRequestDto dto, int adminUserId)
    {
        if (!_bots.IsConfigured)
            throw new InvalidOperationException("اتصال سرویس ربات فعال نیست. تنظیمات سرور را بررسی کنید.");

        var name = (dto.Name ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("نام ربات سامانه الزامی است.");

        var platform = dto.Platform is 1 or 2 ? dto.Platform : 2;
        var incomingToken = (dto.Token ?? "").Trim();

        SystemBotSetting row;
        if (dto.Id is int id && id > 0)
        {
            row = await _db.SystemBotSettings.FirstOrDefaultAsync(x => x.Id == id)
                  ?? throw new InvalidOperationException("ربات سامانه یافت نشد.");
        }
        else
        {
            row = new SystemBotSetting();
            _db.SystemBotSettings.Add(row);
        }

        if (string.IsNullOrWhiteSpace(incomingToken))
        {
            if (string.IsNullOrWhiteSpace(row.Token))
                throw new InvalidOperationException("توکن ربات سامانه را وارد کنید.");
        }
        else
        {
            row.Token = incomingToken;
        }

        row.IsEnabled = dto.IsEnabled;
        row.Platform = platform;
        row.Name = name;
        row.Username = NormalizeOptionalBotUsername(dto.Username);
        row.UpdatedAt = DateTime.Now;
        row.UpdatedByUserId = adminUserId;

        // برای گرفتن Id قبل از Upsert (کلید خارجی pool:system:{id})
        if (row.Id == 0)
            await _db.SaveChangesAsync();

        if (row.IsEnabled)
        {
            var bot = await _bots.UpsertBotAsync(
                row.Name,
                (BotPlatform)row.Platform,
                row.Token,
                row.Username,
                SystemExternalKeyFor(row.Id));
            row.SocialBotId = bot.Id;
            row.Username = bot.Username ?? row.Username;
        }

        await _db.SaveChangesAsync();
        return MapSetting(row);
    }

    public async Task<SystemBotSettingDto> SetSystemBotEnabledAsync(int id, bool isEnabled, int adminUserId)
    {
        var row = await _db.SystemBotSettings.FirstOrDefaultAsync(x => x.Id == id)
                  ?? throw new InvalidOperationException("ربات سامانه یافت نشد.");

        if (isEnabled && string.IsNullOrWhiteSpace(row.Token))
            throw new InvalidOperationException("برای فعال‌سازی، ابتدا توکن را ذخیره کنید.");

        row.IsEnabled = isEnabled;
        row.UpdatedAt = DateTime.Now;
        row.UpdatedByUserId = adminUserId;

        if (isEnabled)
        {
            if (!_bots.IsConfigured)
                throw new InvalidOperationException("اتصال سرویس ربات فعال نیست. تنظیمات سرور را بررسی کنید.");

            var bot = await _bots.UpsertBotAsync(
                row.Name,
                (BotPlatform)row.Platform,
                row.Token,
                row.Username,
                SystemExternalKeyFor(row.Id));
            row.SocialBotId = bot.Id;
            row.Username = bot.Username ?? row.Username;
        }

        await _db.SaveChangesAsync();
        return MapSetting(row);
    }

    public async Task<CompanyBotSetupDto> GetStatusAsync(int companyId)
    {
        var companyName = await _db.Companies.AsNoTracking()
            .Where(c => c.Id == companyId)
            .Select(c => c.CompanyName)
            .FirstOrDefaultAsync();

        var setup = await _db.CompanyBotSetups.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId);

        var activeBots = await ListActiveSystemBotOptionsAsync();
        return Map(setup, companyId, companyName, activeBots);
    }

    public async Task<bool> IsRegisteredAsync(int companyId)
    {
        var setup = await _db.CompanyBotSetups.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId);
        return setup?.Status == CompanyBotStatus.Active;
    }

    public async Task<(List<Guid> BotIds, bool PrefixClubName, string? ClubName)> ResolveSendTargetAsync(int companyId)
    {
        var setup = await _db.CompanyBotSetups.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId);

        if (setup is null || setup.Status != CompanyBotStatus.Active)
            return ([], false, null);

        var clubName = await _db.Companies.AsNoTracking()
            .Where(c => c.Id == companyId)
            .Select(c => c.CompanyName)
            .FirstOrDefaultAsync();

        if (setup.Mode == CompanyBotMode.System)
        {
            if (setup.SocialBotId is Guid linkedId)
            {
                var stillEnabled = await _db.SystemBotSettings.AsNoTracking()
                    .AnyAsync(x => x.SocialBotId == linkedId && x.IsEnabled && x.Token != "");
                if (stillEnabled)
                    return ([linkedId], true, clubName);
            }

            var hasActive = await _db.SystemBotSettings.AsNoTracking()
                .AnyAsync(x => x.IsEnabled && x.Token != "");
            if (!hasActive)
                return ([], true, clubName);

            var bot = await EnsureSystemBotAsync(null);
            return ([bot.Id], true, clubName);
        }

        if (setup.SocialBotId is Guid id)
            return ([id], false, clubName);

        var own = await _bots.GetBotsByExternalKeyAsync(CompanyExternalKey(companyId));
        return (own.Where(b => b.IsActive).Select(b => b.Id).ToList(), false, clubName);
    }

    public async Task<CompanyBotSetupDto> ActivateOwnTokenAsync(int companyId, CompanyBotOwnTokenRequestDto dto)
    {
        if (!_bots.IsConfigured)
            throw new InvalidOperationException("اتصال سرویس ربات فعال نیست. تنظیمات سرور را بررسی کنید.");

        var name = (dto.Name ?? "").Trim();
        var token = (dto.Token ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("نام ربات الزامی است.");
        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("توکن ربات الزامی است.");

        var platform = (BotPlatform)dto.Platform;
        if (platform is not (BotPlatform.Telegram or BotPlatform.Bale))
            throw new InvalidOperationException("پلتفرم ربات نامعتبر است.");

        var bot = await _bots.UpsertBotAsync(
            name,
            platform,
            token,
            dto.Username,
            CompanyExternalKey(companyId));

        var setup = await GetOrCreateAsync(companyId);
        setup.Mode = CompanyBotMode.OwnToken;
        setup.Status = CompanyBotStatus.Active;
        setup.Platform = dto.Platform;
        setup.DisplayName = bot.Name;
        setup.Username = bot.Username;
        setup.SocialBotId = bot.Id;
        setup.RequestNote = null;
        setup.AdminNote = null;
        setup.ResolvedAt = DateTime.Now;
        setup.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return await GetStatusAsync(companyId);
    }

    public async Task<CompanyBotSetupDto> ActivateSystemBotAsync(int companyId, int? systemBotSettingId = null)
    {
        if (!await IsSystemBotAvailableAsync())
            throw new InvalidOperationException("ربات سامانه هنوز توسط پشتیبانی پیکربندی نشده است.");

        var active = await ListActiveSystemBotOptionsAsync();
        if (active.Count == 0)
            throw new InvalidOperationException("ربات سامانه فعالی برای انتخاب وجود ندارد.");

        int chosenId;
        if (systemBotSettingId is int sid && sid > 0)
        {
            if (active.All(x => x.Id != sid))
                throw new InvalidOperationException("ربات انتخاب‌شده فعال نیست یا وجود ندارد.");
            chosenId = sid;
        }
        else if (active.Count == 1)
        {
            chosenId = active[0].Id;
        }
        else
        {
            throw new InvalidOperationException("لطفاً یکی از ربات‌های سامانه فعال را انتخاب کنید.");
        }

        var systemBot = await EnsureSystemBotAsync(chosenId == 0 ? null : chosenId);

        var setup = await GetOrCreateAsync(companyId);
        setup.Mode = CompanyBotMode.System;
        setup.Status = CompanyBotStatus.Active;
        setup.Platform = systemBot.Platform;
        setup.DisplayName = systemBot.Name;
        setup.Username = systemBot.Username;
        setup.SocialBotId = systemBot.Id;
        setup.RequestNote = null;
        setup.AdminNote = null;
        setup.ResolvedAt = DateTime.Now;
        setup.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return await GetStatusAsync(companyId);
    }

    public async Task<CompanyBotSetupDto> RequestCustomBotAsync(int companyId, CompanyBotCustomRequestDto dto)
    {
        var setup = await GetOrCreateAsync(companyId);
        if (setup.Status == CompanyBotStatus.PendingCustom)
            throw new InvalidOperationException("درخواست ربات اختصاصی قبلاً ثبت شده و در انتظار بررسی است.");

        setup.Mode = CompanyBotMode.Custom;
        setup.Status = CompanyBotStatus.PendingCustom;
        setup.Platform = dto.Platform is 1 or 2 ? dto.Platform : 2;
        setup.RequestNote = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
        setup.RequestedAt = DateTime.Now;
        setup.ResolvedAt = null;
        setup.ResolvedByUserId = null;
        setup.AdminNote = null;
        setup.SocialBotId = null;
        setup.DisplayName = null;
        setup.Username = null;
        setup.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return await GetStatusAsync(companyId);
    }

    public async Task<List<BotCustomRequestListItemDto>> ListCustomRequestsAsync(bool pendingOnly = false)
    {
        var q = _db.CompanyBotSetups.AsNoTracking()
            .Where(x => x.Mode == CompanyBotMode.Custom);

        if (pendingOnly)
            q = q.Where(x => x.Status == CompanyBotStatus.PendingCustom);

        var rows = await q
            .OrderByDescending(x => x.RequestedAt)
            .ThenByDescending(x => x.UpdatedAt)
            .Select(x => new
            {
                x.CompanyId,
                x.Mode,
                x.Status,
                x.Platform,
                x.RequestNote,
                x.RequestedAt,
                x.ResolvedAt,
                x.AdminNote,
                x.DisplayName,
                x.Username
            })
            .ToListAsync();

        var companyIds = rows.Select(r => r.CompanyId).Distinct().ToList();
        var names = await _db.Companies.AsNoTracking()
            .Where(c => companyIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.CompanyName);

        return rows.Select(x => new BotCustomRequestListItemDto
        {
            CompanyId = x.CompanyId,
            CompanyName = names.TryGetValue(x.CompanyId, out var n) ? n : null,
            Mode = (int)x.Mode,
            Status = (int)x.Status,
            StatusName = StatusName(x.Status),
            Platform = x.Platform,
            RequestNote = x.RequestNote,
            RequestedAt = x.RequestedAt,
            ResolvedAt = x.ResolvedAt,
            AdminNote = x.AdminNote,
            DisplayName = x.DisplayName,
            Username = x.Username
        }).ToList();
    }

    public async Task<CompanyBotSetupDto> FulfillCustomAsync(BotCustomFulfillRequestDto dto, int adminUserId)
    {
        if (!_bots.IsConfigured)
            throw new InvalidOperationException("اتصال سرویس ربات فعال نیست. تنظیمات سرور را بررسی کنید.");

        var setup = await _db.CompanyBotSetups
            .FirstOrDefaultAsync(x => x.CompanyId == dto.CompanyId)
            ?? throw new InvalidOperationException("درخواست ربات برای این باشگاه یافت نشد.");

        if (setup.Mode != CompanyBotMode.Custom)
            throw new InvalidOperationException("این باشگاه درخواست ربات اختصاصی ندارد.");

        var name = (dto.Name ?? "").Trim();
        var token = (dto.Token ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("نام ربات الزامی است.");
        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("توکن ربات الزامی است.");

        var platform = (BotPlatform)dto.Platform;
        if (platform is not (BotPlatform.Telegram or BotPlatform.Bale))
            throw new InvalidOperationException("پلتفرم ربات نامعتبر است.");

        var bot = await _bots.UpsertBotAsync(
            name,
            platform,
            token,
            dto.Username,
            CompanyExternalKey(dto.CompanyId));

        setup.Status = CompanyBotStatus.Active;
        setup.Platform = dto.Platform;
        setup.DisplayName = bot.Name;
        setup.Username = bot.Username;
        setup.SocialBotId = bot.Id;
        setup.AdminNote = string.IsNullOrWhiteSpace(dto.AdminNote) ? null : dto.AdminNote.Trim();
        setup.ResolvedAt = DateTime.Now;
        setup.ResolvedByUserId = adminUserId;
        setup.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return await GetStatusAsync(dto.CompanyId);
    }

    public async Task<CompanyBotSetupDto> RejectCustomAsync(BotCustomRejectRequestDto dto, int adminUserId)
    {
        var setup = await _db.CompanyBotSetups
            .FirstOrDefaultAsync(x => x.CompanyId == dto.CompanyId)
            ?? throw new InvalidOperationException("درخواست ربات برای این باشگاه یافت نشد.");

        if (setup.Mode != CompanyBotMode.Custom || setup.Status != CompanyBotStatus.PendingCustom)
            throw new InvalidOperationException("درخواست در انتظار برای رد کردن وجود ندارد.");

        setup.Status = CompanyBotStatus.Rejected;
        setup.AdminNote = string.IsNullOrWhiteSpace(dto.AdminNote) ? "رد شد" : dto.AdminNote.Trim();
        setup.ResolvedAt = DateTime.Now;
        setup.ResolvedByUserId = adminUserId;
        setup.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();

        return await GetStatusAsync(dto.CompanyId);
    }

    public async Task<SocialBotInfo> EnsureSystemBotAsync(int? systemBotSettingId = null)
    {
        SystemBotSetting? row = null;
        if (systemBotSettingId is int sid && sid > 0)
        {
            row = await _db.SystemBotSettings.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == sid && x.IsEnabled && x.Token != "");
            if (row is null)
                throw new InvalidOperationException("ربات سامانه انتخاب‌شده فعال نیست.");
        }
        else
        {
            row = await _db.SystemBotSettings.AsNoTracking()
                .Where(x => x.IsEnabled && x.Token != "")
                .OrderBy(x => x.Id)
                .FirstOrDefaultAsync();
        }

        string name;
        string token;
        string? username;
        BotPlatform platform;
        int? rowId = row?.Id;

        if (row is not null)
        {
            name = row.Name;
            token = row.Token;
            username = row.Username;
            platform = (BotPlatform)row.Platform;
        }
        else if (_options.SystemBot.Enabled && !string.IsNullOrWhiteSpace(_options.SystemBot.Token))
        {
            name = string.IsNullOrWhiteSpace(_options.SystemBot.Name) ? "ربات سامانه" : _options.SystemBot.Name.Trim();
            token = _options.SystemBot.Token.Trim();
            username = _options.SystemBot.Username;
            platform = (BotPlatform)_options.SystemBot.Platform;
        }
        else
        {
            throw new InvalidOperationException("توکن ربات سامانه تنظیم نشده است.");
        }

        if (platform is not (BotPlatform.Telegram or BotPlatform.Bale))
            platform = BotPlatform.Bale;

        var externalKey = rowId is int id && id > 0
            ? SystemExternalKeyFor(id)
            : SystemExternalKey;

        var bot = await _bots.UpsertBotAsync(name, platform, token, username, externalKey);

        if (rowId is int editableId)
        {
            var editable = await _db.SystemBotSettings.FirstOrDefaultAsync(x => x.Id == editableId);
            if (editable is not null)
            {
                editable.SocialBotId = bot.Id;
                editable.Username = bot.Username ?? editable.Username;
                editable.UpdatedAt = DateTime.Now;
                await _db.SaveChangesAsync();
            }
        }

        return bot;
    }

    private async Task<CompanyBotSetup> GetOrCreateAsync(int companyId)
    {
        var setup = await _db.CompanyBotSetups.FirstOrDefaultAsync(x => x.CompanyId == companyId);
        if (setup is not null)
            return setup;

        setup = new CompanyBotSetup
        {
            CompanyId = companyId,
            Mode = CompanyBotMode.OwnToken,
            Status = CompanyBotStatus.NotConfigured,
            Platform = 2,
            UpdatedAt = DateTime.Now
        };
        _db.CompanyBotSetups.Add(setup);
        await _db.SaveChangesAsync();
        return setup;
    }

    private static SystemBotSettingDto MapSetting(SystemBotSetting row) => new()
    {
        Id = row.Id,
        IsEnabled = row.IsEnabled,
        IsConfigured = row.IsEnabled && !string.IsNullOrWhiteSpace(row.Token),
        Platform = row.Platform,
        Name = row.Name,
        Username = row.Username,
        HasToken = !string.IsNullOrWhiteSpace(row.Token),
        TokenMasked = MaskToken(row.Token),
        SocialBotId = row.SocialBotId,
        UpdatedAt = row.UpdatedAt
    };

    private static CompanyBotSetupDto Map(
        CompanyBotSetup? setup,
        int companyId,
        string? companyName,
        List<SystemBotOptionDto> activeSystemBots)
    {
        var systemOk = activeSystemBots.Count > 0;
        if (setup is null)
        {
            return new CompanyBotSetupDto
            {
                CompanyId = companyId,
                CompanyName = companyName,
                Mode = 0,
                ModeName = "—",
                Status = (int)CompanyBotStatus.NotConfigured,
                StatusName = StatusName(CompanyBotStatus.NotConfigured),
                Platform = 2,
                IsRegistered = false,
                SystemBotAvailable = systemOk,
                ActiveSystemBots = activeSystemBots
            };
        }

        return new CompanyBotSetupDto
        {
            CompanyId = setup.CompanyId,
            CompanyName = companyName,
            Mode = (int)setup.Mode,
            ModeName = ModeName(setup.Mode),
            Status = (int)setup.Status,
            StatusName = StatusName(setup.Status),
            Platform = setup.Platform,
            DisplayName = setup.DisplayName,
            Username = setup.Username,
            SocialBotId = setup.SocialBotId,
            RequestNote = setup.RequestNote,
            RequestedAt = setup.RequestedAt,
            ResolvedAt = setup.ResolvedAt,
            AdminNote = setup.AdminNote,
            IsRegistered = setup.Status == CompanyBotStatus.Active,
            SystemBotAvailable = systemOk,
            ActiveSystemBots = activeSystemBots
        };
    }

    private static string ModeName(CompanyBotMode mode) => mode switch
    {
        CompanyBotMode.OwnToken => "توکن اختصاصی",
        CompanyBotMode.System => "ربات سامانه",
        CompanyBotMode.Custom => "ربات اختصاصی (درخواست)",
        _ => "—"
    };

    private static string StatusName(CompanyBotStatus status) => status switch
    {
        CompanyBotStatus.NotConfigured => "پیکربندی نشده",
        CompanyBotStatus.Active => "فعال",
        CompanyBotStatus.PendingCustom => "در انتظار ساخت اختصاصی",
        CompanyBotStatus.Rejected => "رد شده",
        _ => "—"
    };

    private static string? MaskToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;
        token = token.Trim();
        if (token.Length <= 10)
            return "****";
        return token[..4] + "****" + token[^4..];
    }

    /// <summary>شماره موبایل را به‌عنوان یوزرنیم ربات قبول نکن.</summary>
    private static string? NormalizeOptionalBotUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return null;
        username = username.Trim().TrimStart('@');
        var digits = new string(username.Where(char.IsDigit).ToArray());
        if (digits.Length >= 10 && digits.Length == username.Count(char.IsLetterOrDigit))
            return null;
        return username;
    }
}
