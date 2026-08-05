using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using pool.Configuration;
using pool.Helper;

namespace pool.Services;

public class SocialBotsClient
{
    private readonly HttpClient _http;
    private readonly SocialBotsOptions _options;
    private readonly ILogger<SocialBotsClient> _logger;
    private readonly SemaphoreSlim _authLock = new(1, 1);
    private string? _cachedJwt;
    private DateTime _jwtExpiresAt = DateTime.MinValue;

    public SocialBotsClient(HttpClient http, IOptions<SocialBotsOptions> options, ILogger<SocialBotsClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
        if (!string.IsNullOrWhiteSpace(_options.BaseUrl))
            _http.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");
    }

    public bool IsConfigured =>
        _options.Enabled &&
        !string.IsNullOrWhiteSpace(_options.BaseUrl) &&
        (!string.IsNullOrWhiteSpace(_options.ApiKey) ||
         (!string.IsNullOrWhiteSpace(_options.Username) && !string.IsNullOrWhiteSpace(_options.Password)));

    public async Task<JsonElement> GetActivityAsync(
        Guid? botId,
        int? type,
        int page,
        int pageSize,
        DateTime? from = null,
        DateTime? to = null,
        string? phone = null,
        string? q = null,
        bool? linkedOnly = null,
        CancellationToken ct = default)
    {
        var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (botId.HasValue) qs.Add($"botId={botId}");
        if (type.HasValue) qs.Add($"type={type}");
        if (from.HasValue) qs.Add($"from={Uri.EscapeDataString(from.Value.ToString("o"))}");
        if (to.HasValue) qs.Add($"to={Uri.EscapeDataString(to.Value.ToString("o"))}");
        if (!string.IsNullOrWhiteSpace(phone)) qs.Add($"phone={Uri.EscapeDataString(phone)}");
        if (!string.IsNullOrWhiteSpace(q)) qs.Add($"q={Uri.EscapeDataString(q)}");
        if (linkedOnly.HasValue) qs.Add($"linkedOnly={(linkedOnly.Value ? "true" : "false")}");
        return await SendAsync(HttpMethod.Get, $"api/activity?{string.Join('&', qs)}", null, ct);
    }

    public async Task<JsonElement> GetSummaryAsync(Guid? botId, CancellationToken ct = default)
    {
        var q = botId.HasValue ? $"?botId={botId}" : "";
        return await SendAsync(HttpMethod.Get, $"api/activity/summary{q}", null, ct);
    }

    public async Task<JsonElement> GetBotsAsync(CancellationToken ct = default) =>
        await SendAsync(HttpMethod.Get, "api/bots", null, ct);

    public async Task<JsonElement> GetBotUsersAsync(
        Guid botId,
        int page = 1,
        int pageSize = 20,
        string? phone = null,
        string? q = null,
        bool? linkedOnly = null,
        CancellationToken ct = default)
    {
        var qs = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (!string.IsNullOrWhiteSpace(phone)) qs.Add($"phone={Uri.EscapeDataString(phone)}");
        if (!string.IsNullOrWhiteSpace(q)) qs.Add($"q={Uri.EscapeDataString(q)}");
        if (linkedOnly.HasValue) qs.Add($"linkedOnly={(linkedOnly.Value ? "true" : "false")}");
        return await SendAsync(HttpMethod.Get, $"api/bots/{botId}/users?{string.Join('&', qs)}", null, ct);
    }

    public record BotBulkSendStat(Guid BotId, string Name, string? Username, int Platform, int Sent, int Skipped, int Failed);
    public record BulkSendByPhoneResult(int Sent, int Skipped, int Failed, IReadOnlyList<BotBulkSendStat> ByBot);

    public async Task<BulkSendByPhoneResult> SendBulkByPhoneAsync(
        IEnumerable<(string Phone, string Text)> items,
        IEnumerable<Guid>? botIds = null,
        CancellationToken ct = default)
    {
        if (!IsConfigured)
            throw new ExternalServiceException("SocialBots", UserErrorMessages.Bot);

        var list = items.ToList();
        var payload = new
        {
            botId = (Guid?)null,
            botIds = botIds?.ToList(),
            items = list.Select(i => new { phone = i.Phone, text = i.Text }).ToList()
        };

        var json = await SendAsync(HttpMethod.Post, "api/messages/send-bulk-by-phone", payload, ct);
        var sent = json.TryGetProperty("sent", out var s) ? s.GetInt32() : 0;
        var skipped = json.TryGetProperty("skipped", out var sk) ? sk.GetInt32() : 0;
        var failed = json.TryGetProperty("failed", out var f) ? f.GetInt32() : 0;
        var byBot = new List<BotBulkSendStat>();
        if (json.TryGetProperty("byBot", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var x in arr.EnumerateArray())
            {
                Guid id = Guid.Empty;
                if (x.TryGetProperty("botId", out var idProp) && idProp.ValueKind == JsonValueKind.String)
                    Guid.TryParse(idProp.GetString(), out id);

                byBot.Add(new BotBulkSendStat(
                    id,
                    x.TryGetProperty("name", out var n) ? (n.GetString() ?? "ربات") : "ربات",
                    x.TryGetProperty("username", out var u) ? u.GetString() : null,
                    x.TryGetProperty("platform", out var p) && p.ValueKind == JsonValueKind.Number ? p.GetInt32() : 0,
                    x.TryGetProperty("sent", out var bs) ? bs.GetInt32() : 0,
                    x.TryGetProperty("skipped", out var bsk) ? bsk.GetInt32() : 0,
                    x.TryGetProperty("failed", out var bf) ? bf.GetInt32() : 0
                ));
            }
        }

        return new BulkSendByPhoneResult(sent, skipped, failed, byBot);
    }

    private async Task<JsonElement> SendAsync(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        if (!IsConfigured)
            throw new ExternalServiceException("SocialBots", UserErrorMessages.Bot);

        try
        {
            async Task<HttpResponseMessage> Once(bool forceRefresh)
            {
                using var req = new HttpRequestMessage(method, path);
                await ApplyAuthAsync(req, forceRefresh, ct);
                if (body is not null)
                {
                    var raw = JsonSerializer.Serialize(body);
                    req.Content = new StringContent(raw, Encoding.UTF8, "application/json");
                }
                return await _http.SendAsync(req, ct);
            }

            using var res = await Once(false);
            var text = await res.Content.ReadAsStringAsync(ct);

            if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized && string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                _cachedJwt = null;
                using var res2 = await Once(true);
                text = await res2.Content.ReadAsStringAsync(ct);
                if (!res2.IsSuccessStatusCode)
                {
                    _logger.LogWarning("SocialBots {Path} failed: {Status} {Body}", path, (int)res2.StatusCode, text);
                    throw new ExternalServiceException("SocialBots", UserErrorMessages.Bot);
                }
                return JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text).RootElement.Clone();
            }

            if (!res.IsSuccessStatusCode)
            {
                _logger.LogWarning("SocialBots {Path} failed: {Status} {Body}", path, (int)res.StatusCode, text);
                if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
                    return JsonDocument.Parse("""{"ok":false,"sent":0,"skipped":0,"failed":0,"byBot":[]}""").RootElement.Clone();
                throw new ExternalServiceException("SocialBots", UserErrorMessages.Bot);
            }

            return JsonDocument.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text).RootElement.Clone();
        }
        catch (ExternalServiceException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or ObjectDisposedException)
        {
            _logger.LogError(ex, "SocialBots unreachable for {Method} {Path}", method, path);
            throw new ExternalServiceException("SocialBots", UserErrorMessages.Bot, ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SocialBots unexpected error for {Method} {Path}", method, path);
            throw new ExternalServiceException("SocialBots", UserErrorMessages.Bot, ex);
        }
    }

    private async Task ApplyAuthAsync(HttpRequestMessage req, bool forceRefresh, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            req.Headers.TryAddWithoutValidation("X-Api-Key", _options.ApiKey);
            return;
        }

        var jwt = await GetJwtAsync(forceRefresh, ct);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
    }

    private async Task<string> GetJwtAsync(bool forceRefresh, CancellationToken ct)
    {
        if (!forceRefresh && !string.IsNullOrWhiteSpace(_cachedJwt) && DateTime.UtcNow < _jwtExpiresAt)
            return _cachedJwt!;

        await _authLock.WaitAsync(ct);
        try
        {
            if (!forceRefresh && !string.IsNullOrWhiteSpace(_cachedJwt) && DateTime.UtcNow < _jwtExpiresAt)
                return _cachedJwt!;

            var payload = new { username = _options.Username, password = _options.Password };
            using var res = await _http.PostAsJsonAsync("api/auth/login", payload, ct);
            var body = await res.Content.ReadAsStringAsync(ct);
            if (!res.IsSuccessStatusCode)
            {
                _logger.LogWarning("SocialBots login failed: {Status} {Body}", (int)res.StatusCode, body);
                throw new ExternalServiceException("SocialBots", UserErrorMessages.Bot);
            }

            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("token", out var tokenProp))
            {
                _logger.LogWarning("SocialBots login response missing token: {Body}", body);
                throw new ExternalServiceException("SocialBots", UserErrorMessages.Bot);
            }

            _cachedJwt = tokenProp.GetString();
            _jwtExpiresAt = DateTime.UtcNow.AddHours(12);
            return _cachedJwt ?? throw new ExternalServiceException("SocialBots", UserErrorMessages.Bot);
        }
        catch (ExternalServiceException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            _logger.LogError(ex, "SocialBots login unreachable");
            throw new ExternalServiceException("SocialBots", UserErrorMessages.Bot, ex);
        }
        finally
        {
            _authLock.Release();
        }
    }
}
