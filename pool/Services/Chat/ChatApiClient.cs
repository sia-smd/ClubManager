using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using pool.Configuration;
using pool.Models.Dtos.Chat;

namespace pool.Services.Chat;

public class ChatApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;
    private readonly ChatOptions _options;
    private readonly ILogger<ChatApiClient> _logger;

    public ChatApiClient(HttpClient http, IOptions<ChatOptions> options, ILogger<ChatApiClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
        if (!string.IsNullOrWhiteSpace(_options.BaseUrl))
            _http.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");
    }

    public bool IsConfigured =>
        _options.IsActive && !string.IsNullOrWhiteSpace(_options.BaseUrl) && !string.IsNullOrWhiteSpace(_options.SiteKey);

    public string DescribeConfig() =>
        $"HasChat={_options.HasChat}, Enabled={_options.Enabled}, IsActive={_options.IsActive}, BaseUrl={_options.BaseUrl}, SiteKey={(string.IsNullOrWhiteSpace(_options.SiteKey) ? "(empty)" : "set")}";

    public async Task<bool> IsReachableAsync(CancellationToken ct = default)
    {
        if (!IsConfigured)
        {
            ChatDiagnostics.Warn(_logger, $"Reachability skipped — not configured ({DescribeConfig()})");
            return false;
        }

        try
        {
            using var response = await _http.GetAsync("demo.html", ct);
            var ok = response.IsSuccessStatusCode;
            ChatDiagnostics.Info(_logger,
                ok
                    ? $"Server reachable at {_options.BaseUrl} (HTTP {(int)response.StatusCode})"
                    : $"Server responded but not OK: HTTP {(int)response.StatusCode} from {_options.BaseUrl}");
            return ok;
        }
        catch (Exception ex)
        {
            ChatDiagnostics.Error(_logger, ex, $"Server UNREACHABLE at {_options.BaseUrl}");
            return false;
        }
    }

    public async Task<ChatAuthResponseDto?> CreateSessionAsync(
        string username,
        string displayName,
        string externalUserId,
        string? avatarUrl = null,
        CancellationToken ct = default)
    {
        ChatDiagnostics.Info(_logger, $"CreateSession → username={username}, externalUserId={externalUserId}");

        using var request = CreateSiteKeyRequest(HttpMethod.Post, "api/auth/session", new ChatSessionRequestDto
        {
            Username = username,
            DisplayName = displayName,
            ExternalUserId = externalUserId,
            AvatarUrl = avatarUrl
        });

        var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            ChatDiagnostics.Error(_logger,
                $"CreateSession FAILED for {username}: HTTP {(int)response.StatusCode} — {body}");
            return null;
        }

        var auth = await response.Content.ReadFromJsonAsync<ChatAuthResponseDto>(JsonOptions, ct);
        ChatDiagnostics.Info(_logger,
            $"CreateSession OK for {username} → chatUserId={auth?.UserId}, siteRole={auth?.SiteRole}, canCreateGroup={auth?.CanCreateGroup}");
        return auth;
    }

    public async Task<ChatProvisionResponseDto?> ProvisionUserAsync(
        string username,
        string displayName,
        string externalUserId,
        string? avatarUrl = null,
        CancellationToken ct = default)
    {
        ChatDiagnostics.Info(_logger, $"ProvisionUser → username={username}, externalUserId={externalUserId}");

        using var request = CreateSiteKeyRequest(HttpMethod.Post, "api/users/provision", new ChatProvisionRequestDto
        {
            Username = username,
            DisplayName = displayName,
            ExternalUserId = externalUserId,
            AvatarUrl = avatarUrl
        });

        var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            ChatDiagnostics.Warn(_logger,
                $"ProvisionUser FAILED for {username}: HTTP {(int)response.StatusCode} — {body}");
            return null;
        }

        return await response.Content.ReadFromJsonAsync<ChatProvisionResponseDto>(JsonOptions, ct);
    }

    public async Task<ChatUserAccessDto?> SetUserAccessAsync(
        string username,
        string? siteRole = null,
        bool? canCreateGroup = null,
        bool? canCreateChannel = null,
        CancellationToken ct = default)
    {
        using var request = CreateSiteKeyRequest(HttpMethod.Put, $"api/users/{Uri.EscapeDataString(username)}/access", new SetUserAccessRequestDto
        {
            SiteRole = siteRole,
            CanCreateGroup = canCreateGroup,
            CanCreateChannel = canCreateChannel
        });

        var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            ChatDiagnostics.Warn(_logger,
                $"SetUserAccess FAILED for {username}: HTTP {(int)response.StatusCode} — {body}");
            return null;
        }

        return await response.Content.ReadFromJsonAsync<ChatUserAccessDto>(JsonOptions, ct);
    }

    public async Task<Guid?> CreateGroupAsync(
        string token,
        string name,
        string? description,
        IEnumerable<Guid> memberIds,
        string? externalRefId = null,
        CancellationToken ct = default) =>
        await CreateChatAsync(token, "api/chats/group", "GROUP", name, description, memberIds, externalRefId, ct);

    public async Task<Guid?> CreateChannelAsync(
        string token,
        string name,
        string? description,
        IEnumerable<Guid>? memberIds = null,
        string? externalRefId = null,
        CancellationToken ct = default) =>
        await CreateChatAsync(token, "api/chats/channel", "CHANNEL", name, description, memberIds, externalRefId, ct);

    public async Task<bool> JoinChannelAsync(string token, Guid chatId, CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Post, $"api/chats/{chatId}/join", token);
        var response = await _http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
            return true;

        var body = await response.Content.ReadAsStringAsync(ct);
        ChatDiagnostics.Warn(_logger,
            $"JoinChannel FAILED chat={chatId}: HTTP {(int)response.StatusCode} — {body}");
        return false;
    }

    public async Task<bool> AddMemberAsync(string token, Guid chatId, Guid userId, Guid? roleId = null, CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Post, $"api/chats/{chatId}/members", token);
        request.Content = JsonContent.Create(new ChatAddMemberRequestDto
        {
            UserId = userId,
            RoleId = roleId
        });

        var response = await _http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
            return true;

        var body = await response.Content.ReadAsStringAsync(ct);
        ChatDiagnostics.Warn(_logger,
            $"AddMember FAILED chat={chatId} user={userId} role={roleId}: HTTP {(int)response.StatusCode} — {body}");
        return false;
    }

    public async Task<List<ChatRoleDto>> GetRolesAsync(string token, Guid chatId, CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(HttpMethod.Get, $"api/roles/{chatId}", token);
        var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            return [];

        return await response.Content.ReadFromJsonAsync<List<ChatRoleDto>>(JsonOptions, ct) ?? [];
    }

    public async Task<Guid?> EnsureCoachRoleAsync(string token, Guid chatId, CancellationToken ct = default)
    {
        var roles = await GetRolesAsync(token, chatId, ct);
        var existing = roles.FirstOrDefault(r => r.Name is "مربی" or "استاد");
        if (existing is not null)
            return existing.Id;

        var member = roles.FirstOrDefault(r => r.Name == "Member" || r.IsDefault);
        var permissions = new Dictionary<string, bool>
        {
            ["SendMessage"] = true,
            ["SendFile"] = true,
            ["SendImage"] = true,
            ["SendVoice"] = true,
            ["PinMessage"] = false,
            ["RemoveMembers"] = false,
            ["ViewMembers"] = true,
            ["ViewUserProfile"] = true,
            ["ManageRoles"] = false,
            ["DeleteMessage"] = false
        };

        using var request = CreateAuthorizedRequest(HttpMethod.Post, $"api/roles/{chatId}", token);
        request.Content = JsonContent.Create(new ChatCreateRoleRequestDto
        {
            Name = "مربی",
            Color = member?.Color ?? "#f59e0b",
            Priority = 25,
            Permissions = permissions
        });

        var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            ChatDiagnostics.Warn(_logger,
                $"CreateCoachRole FAILED chat={chatId}: HTTP {(int)response.StatusCode} — {body}");
            return member?.Id;
        }

        roles = await GetRolesAsync(token, chatId, ct);
        return roles.FirstOrDefault(r => r.Name is "مربی" or "استاد")?.Id ?? member?.Id;
    }

    public async Task<Guid?> GetGroupAdminRoleIdAsync(string token, Guid chatId, CancellationToken ct = default)
    {
        var roles = await GetRolesAsync(token, chatId, ct);
        return roles.FirstOrDefault(r => r.Name == "Admin")?.Id;
    }

    public async Task<bool> SetMemberRoleAsync(string token, Guid chatId, Guid userId, Guid roleId, CancellationToken ct = default)
    {
        using var request = CreateAuthorizedRequest(
            HttpMethod.Put,
            $"api/roles/{chatId}/members/{userId}/role/{roleId}",
            token);

        var response = await _http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
            return true;

        var body = await response.Content.ReadAsStringAsync(ct);
        ChatDiagnostics.Warn(_logger,
            $"SetMemberRole FAILED chat={chatId} user={userId}: HTTP {(int)response.StatusCode} — {body}");
        return false;
    }

    private async Task<Guid?> CreateChatAsync(
        string token,
        string endpoint,
        string kind,
        string name,
        string? description,
        IEnumerable<Guid>? memberIds,
        string? externalRefId,
        CancellationToken ct)
    {
        ChatDiagnostics.Info(_logger,
            $"Create{kind} → name=\"{name}\", externalRefId={externalRefId ?? "(null)"}, members={memberIds?.Count() ?? 0}");

        using var request = CreateAuthorizedRequest(HttpMethod.Post, endpoint, token);
        request.Content = JsonContent.Create(new ChatCreateRequestDto
        {
            Type = kind.Equals("CHANNEL", StringComparison.OrdinalIgnoreCase) ? "Channel" : "Group",
            Name = name,
            Description = description,
            MemberUserIds = memberIds?.Distinct().ToList(),
            ExternalRefId = externalRefId
        });

        var response = await _http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadFromJsonAsync<ChatIdResponseDto>(JsonOptions, ct);
            ChatDiagnostics.Info(_logger, $"Create{kind} OK → id={body?.Id}");
            return body?.Id;
        }

        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            var conflict = await response.Content.ReadFromJsonAsync<ChatConflictResponseDto>(JsonOptions, ct);
            if (conflict?.ExistingChatId != Guid.Empty)
            {
                ChatDiagnostics.Info(_logger,
                    $"Create{kind} conflict — reusing existing id={conflict!.ExistingChatId} for {externalRefId}");
                return conflict.ExistingChatId;
            }
        }

        var errorBody = await response.Content.ReadAsStringAsync(ct);
        ChatDiagnostics.Error(_logger,
            $"Create{kind} FAILED name=\"{name}\": HTTP {(int)response.StatusCode} — {errorBody}");
        return null;
    }

    private HttpRequestMessage CreateSiteKeyRequest(HttpMethod method, string relativeUrl, object? body = null)
    {
        var request = new HttpRequestMessage(method, relativeUrl);
        request.Headers.TryAddWithoutValidation("X-Site-Key", _options.SiteKey);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return request;
    }

    private static HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string relativeUrl, string token)
    {
        var request = new HttpRequestMessage(method, relativeUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
}
