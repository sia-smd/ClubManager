using pool.Models.Dtos.Admin;
using pool.Helper;
using SocialBots.Infrastructure.Abstractions;

namespace pool.Services;

/// <summary>ارسال چندکاناله: پیامک و/یا ربات — ربات از SocialBots embed داخل همین اپ.</summary>
public class ClubNotifyService
{
    private readonly CompanySubscriptionService _subscription;
    private readonly CompanyBotSetupService _botSetup;
    private readonly ISocialBotsApp _bots;
    private readonly ILogger<ClubNotifyService> _logger;

    public ClubNotifyService(
        CompanySubscriptionService subscription,
        CompanyBotSetupService botSetup,
        ISocialBotsApp bots,
        ILogger<ClubNotifyService> logger)
    {
        _subscription = subscription;
        _botSetup = botSetup;
        _bots = bots;
        _logger = logger;
    }

    public bool IsSocialBotsConfigured => _bots.IsConfigured;

    public async Task<List<BotChannelOptionDto>> GetBotChannelsAsync(int? companyId = null, CancellationToken ct = default)
    {
        if (!_bots.IsConfigured)
            return [];

        try
        {
            IEnumerable<SocialBotInfo> bots;
            if (companyId is > 0)
            {
                var (ids, _, _) = await _botSetup.ResolveSendTargetAsync(companyId.Value);
                if (ids.Count == 0)
                    return [];
                var all = await _bots.GetBotsAsync(ct);
                bots = all.Where(b => b.IsActive && ids.Contains(b.Id));
            }
            else
            {
                bots = (await _bots.GetBotsAsync(ct)).Where(b => b.IsActive);
            }

            return bots
                .Select(b => new BotChannelOptionDto
                {
                    Id = b.Id,
                    Name = string.IsNullOrWhiteSpace(b.Name) ? "" : b.Name,
                    Username = b.Username,
                    Platform = b.Platform
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed loading SocialBots channel list");
            return [];
        }
    }

    public async Task<SendSmsResultDto> SendAsync(
        int companyId,
        SendSmsRequestDto dto,
        int? userId,
        CancellationToken ct = default)
    {
        var useSms = dto.ChannelSms;
        var useBots = dto.ChannelBale;
        if (!useSms && !useBots)
            return Fail("حداقل یک کانال ارسال انتخاب کنید (پیامک، تلگرام یا بله).");

        var channels = new List<NotifyChannelResultDto>();
        var parts = new List<string>();
        var smsCount = 0;
        var botCount = 0;

        if (useSms)
        {
            var sms = await _subscription.SendSmsAsync(companyId, dto, userId);
            var smsPart = ToSmsChannel(sms);
            channels.Add(smsPart);
            parts.Add(smsPart.Message);
            if (sms.Success)
                smsCount = sms.SentCount;
            else if (!useBots)
                return FailResult(sms.Message, channels);
        }

        if (useBots)
        {
            if (!await _subscription.HasBotAsync(companyId))
            {
                var noSub = new NotifyChannelResultDto
                {
                    Key = "bot",
                    Title = "ربات",
                    Message = "اشتراک ربات برای این باشگاه فعال نیست."
                };
                channels.Add(noSub);
                parts.Add(noSub.Message);
                if (!useSms)
                    return FailResult(noSub.Message, channels);
            }
            else
            {
                var botParts = await SendToBotsAsync(
                    companyId,
                    mobiles: await _subscription.ResolveSmsMobilesAsync(companyId, dto),
                    text: (dto.MessageBody ?? "").Trim(),
                    botIds: dto.BotIds,
                    ct);
                channels.AddRange(botParts.Channels);
                parts.AddRange(botParts.Parts);
                botCount = botParts.Sent;
            }
        }

        return BuildResult(useSms, useBots, smsCount, botCount, parts, channels);
    }

    public async Task<SendSmsResultDto> SendPersonalizedAsync(
        int companyId,
        List<PersonalizedSmsItemDto> items,
        int? userId,
        bool channelSms,
        bool channelBale,
        List<Guid>? botIds,
        CancellationToken ct = default)
    {
        if (!channelSms && !channelBale)
            return Fail("حداقل یک کانال ارسال انتخاب کنید (پیامک، تلگرام یا بله).");

        var channels = new List<NotifyChannelResultDto>();
        var parts = new List<string>();
        var smsCount = 0;
        var botCount = 0;

        if (channelSms)
        {
            var sms = await _subscription.SendPersonalizedSmsAsync(companyId, items, userId);
            var smsPart = ToSmsChannel(sms);
            channels.Add(smsPart);
            parts.Add(smsPart.Message);
            if (sms.Success)
                smsCount = sms.SentCount;
            else if (!channelBale)
                return FailResult(sms.Message, channels);
        }

        if (channelBale)
        {
            if (!await _subscription.HasBotAsync(companyId))
            {
                var noSub = new NotifyChannelResultDto
                {
                    Key = "bot",
                    Title = "ربات",
                    Message = "اشتراک ربات برای این باشگاه فعال نیست."
                };
                channels.Add(noSub);
                parts.Add(noSub.Message);
                if (!channelSms)
                    return FailResult(noSub.Message, channels);
            }
            else
            {
                var prepared = await _subscription.ResolvePersonalizedMobilesAsync(companyId, items);
                var botParts = await SendToBotsAsync(companyId, prepared, botIds, ct);
                channels.AddRange(botParts.Channels);
                parts.AddRange(botParts.Parts);
                botCount = botParts.Sent;
            }
        }

        return BuildResult(channelSms, channelBale, smsCount, botCount, parts, channels);
    }

    private async Task<(int Sent, List<string> Parts, List<NotifyChannelResultDto> Channels)> SendToBotsAsync(
        int companyId,
        List<string> mobiles,
        string text,
        List<Guid>? botIds,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(text) || mobiles.Count == 0)
        {
            var empty = new NotifyChannelResultDto
            {
                Key = "bot",
                Title = "ربات",
                Message = "ربات: گیرنده‌ای با شماره پیدا نشد."
            };
            return (0, [empty.Message], [empty]);
        }

        return await SendToBotsAsync(companyId, mobiles.Select(m => (m, text)).ToList(), botIds, ct);
    }

    private async Task<(int Sent, List<string> Parts, List<NotifyChannelResultDto> Channels)> SendToBotsAsync(
        int companyId,
        List<(string Phone, string Text)> prepared,
        List<Guid>? botIds,
        CancellationToken ct)
    {
        if (!_bots.IsConfigured)
        {
            var miss = new NotifyChannelResultDto
            {
                Key = "bot",
                Title = "ربات",
                Message = UserErrorMessages.Bot
            };
            return (0, [miss.Message], [miss]);
        }

        if (prepared.Count == 0)
        {
            var empty = new NotifyChannelResultDto
            {
                Key = "bot",
                Title = "ربات",
                Message = "ربات: گیرنده‌ای با شماره پیدا نشد."
            };
            return (0, [empty.Message], [empty]);
        }

        try
        {
            var (resolvedIds, prefixClub, clubName) = await _botSetup.ResolveSendTargetAsync(companyId);
            if (resolvedIds.Count == 0)
            {
                var noBot = new NotifyChannelResultDto
                {
                    Key = "bot",
                    Title = "ربات",
                    Message = "ربات این باشگاه هنوز راه‌اندازی نشده است."
                };
                return (0, [noBot.Message], [noBot]);
            }

            var targetIds = botIds is { Count: > 0 }
                ? resolvedIds.Where(botIds.Contains).ToList()
                : resolvedIds;

            if (targetIds.Count == 0)
                targetIds = resolvedIds;

            var payload = prepared;
            if (prefixClub)
            {
                var label = string.IsNullOrWhiteSpace(clubName) ? "باشگاه" : clubName.Trim();
                payload = prepared
                    .Select(p => (p.Phone, Text: $"🏷 {label}\n\n{p.Text}"))
                    .ToList();
            }

            var bulk = await _bots.SendBulkByPhoneAsync(payload, targetIds, ct);
            var channels = new List<NotifyChannelResultDto>();
            var parts = new List<string>();

            if (bulk.ByBot.Count == 0)
            {
                var fallback = new NotifyChannelResultDto
                {
                    Key = "bot",
                    Title = "ربات",
                    Sent = bulk.Sent,
                    Skipped = bulk.Skipped,
                    Failed = bulk.Failed,
                    Message = FormatBotLine("ربات", null, bulk.Sent, bulk.Skipped, bulk.Failed)
                };
                channels.Add(fallback);
                parts.Add(fallback.Message);
                return (bulk.Sent, parts, channels);
            }

            foreach (var b in bulk.ByBot)
            {
                var title = PlatformLabel(b.Platform);
                var line = FormatBotLine(title, b.Username, b.Sent, b.Skipped, b.Failed);
                var ch = new NotifyChannelResultDto
                {
                    Key = PlatformKey(b.Platform),
                    Title = string.IsNullOrWhiteSpace(b.Username) ? title : $"{title} (@{b.Username.TrimStart('@')})",
                    Sent = b.Sent,
                    Skipped = b.Skipped,
                    Failed = b.Failed,
                    Message = line
                };
                channels.Add(ch);
                parts.Add(line);
            }

            return (bulk.Sent, parts, channels);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Bot notify failed via embedded SocialBots");
            var fail = new NotifyChannelResultDto
            {
                Key = "bot",
                Title = "ربات",
                Failed = 1,
                Message = UserErrorMessages.Bot
            };
            return (0, [fail.Message], [fail]);
        }
    }

    private static NotifyChannelResultDto ToSmsChannel(SendSmsResultDto sms)
    {
        string msg;
        if (sms.Success)
        {
            msg = sms.SentCount == 1 ? "۱ پیامک ارسال شد" : $"{sms.SentCount} پیامک ارسال شد";
            if (!string.IsNullOrWhiteSpace(sms.Message) &&
                !sms.Message.Contains("بله", StringComparison.Ordinal) &&
                !sms.Message.Contains("تلگرام", StringComparison.Ordinal))
            {
                msg = sms.Message.StartsWith("پیامک", StringComparison.Ordinal)
                    ? sms.Message
                    : "پیامک: " + sms.Message;
            }
        }
        else
        {
            msg = string.IsNullOrWhiteSpace(sms.Message)
                ? "پیامک: ارسال ناموفق بود"
                : (sms.Message.StartsWith("پیامک", StringComparison.Ordinal) ? sms.Message : "پیامک: " + sms.Message);
        }

        return new NotifyChannelResultDto
        {
            Key = "sms",
            Title = "پیامک (SMS)",
            Sent = sms.Success ? sms.SentCount : 0,
            Failed = sms.Success ? 0 : 1,
            Message = msg
        };
    }

    private static string FormatBotLine(string platform, string? username, int sent, int skipped, int failed)
    {
        var bits = new List<string>();
        var handle = string.IsNullOrWhiteSpace(username) ? "" : $" (@{username.TrimStart('@')})";
        if (sent > 0)
            bits.Add(sent == 1 ? $"۱ پیام در {platform}{handle} ارسال شد" : $"{sent} پیام در {platform}{handle} ارسال شد");
        if (skipped > 0)
            bits.Add($"{skipped} نفر در {platform} احراز نشده‌اند");
        if (failed > 0)
            bits.Add($"{failed} ارسال {platform} ناموفق بود");
        if (bits.Count == 0)
            bits.Add($"{platform}{handle}: ارسال انجام نشد");
        return string.Join(" — ", bits);
    }

    private static string PlatformLabel(int platform) => platform switch
    {
        1 => "تلگرام",
        2 => "بله",
        _ => "ربات"
    };

    private static string PlatformKey(int platform) => platform switch
    {
        1 => "telegram",
        2 => "bale",
        _ => "bot"
    };

    private static SendSmsResultDto Fail(string message) =>
        new() { Success = false, Message = message };

    private static SendSmsResultDto FailResult(string message, List<NotifyChannelResultDto> channels) =>
        new()
        {
            Success = false,
            Message = message,
            Channels = channels
        };

    private static SendSmsResultDto BuildResult(
        bool useSms,
        bool useBots,
        int smsCount,
        int botCount,
        List<string> parts,
        List<NotifyChannelResultDto> channels)
    {
        var ok = (useSms && smsCount > 0) || (useBots && botCount > 0);
        return new SendSmsResultDto
        {
            Success = ok,
            SentCount = smsCount + botCount,
            SmsSentCount = smsCount,
            BotSentCount = botCount,
            Message = string.Join(" — ", parts.Where(p => !string.IsNullOrWhiteSpace(p))),
            Channels = channels
        };
    }
}
