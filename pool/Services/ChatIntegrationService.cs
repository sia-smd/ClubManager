using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using pool.Configuration;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Chat;
using pool.Services.Chat;

namespace pool.Services;

public class ChatIntegrationService
{
    private readonly PoolManagerContext _db;
    private readonly ChatApiClient _chatApi;
    private readonly ChatOptions _options;
    private readonly ILogger<ChatIntegrationService> _logger;

    public ChatIntegrationService(
        PoolManagerContext db,
        ChatApiClient chatApi,
        IOptions<ChatOptions> options,
        ILogger<ChatIntegrationService> logger)
    {
        _db = db;
        _chatApi = chatApi;
        _options = options.Value;
        _logger = logger;
    }

    public bool IsEnabled => _chatApi.IsConfigured;

    public string GetBaseUrl() => _options.BaseUrl.TrimEnd('/');

    public async Task<ChatAuthResponseDto?> CreateUserSessionAsync(User user, CancellationToken ct = default)
    {
        if (!IsEnabled)
            return null;

        return await EnsureChatUserAsync(user, ct);
    }

    public string BuildEmbedUrl(string token, Guid? chatId = null)
    {
        var query = new List<string>
        {
            $"token={Uri.EscapeDataString(token)}",
            $"baseUrl={Uri.EscapeDataString(_options.BaseUrl.TrimEnd('/'))}"
        };

        if (chatId is Guid id && id != Guid.Empty)
            query.Add($"chatId={id}");

        return $"{_options.BaseUrl.TrimEnd('/')}/embed?{string.Join("&", query)}";
    }

    public async Task SyncAllCompaniesAsync(CancellationToken ct = default)
    {
        await BackfillCompanyChatDataAsync(companyId: null, ct);
    }

    public async Task<ChatBackfillResultDto> BackfillCompanyChatDataAsync(int? companyId = null, CancellationToken ct = default)
    {
        var result = new ChatBackfillResultDto();
        ChatDiagnostics.Info(_logger, $"BackfillCompanyChatData started companyId={companyId?.ToString() ?? "ALL"} — {_chatApi.DescribeConfig()}");

        if (!IsEnabled)
        {
            ChatDiagnostics.Error(_logger, $"Backfill SKIPPED — Chat disabled ({_chatApi.DescribeConfig()})");
            return result;
        }

        if (!await _chatApi.IsReachableAsync(ct))
        {
            ChatDiagnostics.Error(_logger, "Backfill SKIPPED — Chat server not reachable");
            return result;
        }

        var chatCompanyIds = await GetChatSubscribedCompanyIdsAsync(ct);
        if (chatCompanyIds.Count == 0)
        {
            ChatDiagnostics.Info(_logger, "Backfill SKIPPED — no companies with chat subscription");
            return result;
        }

        var companiesQuery = _db.Companies.AsNoTracking()
            .Where(c => c.IsActive != false && chatCompanyIds.Contains(c.Id));
        if (companyId is int cid)
            companiesQuery = companiesQuery.Where(c => c.Id == cid);

        var companies = await companiesQuery.OrderBy(c => c.Id).ToListAsync(ct);
        result.CompaniesProcessed = companies.Count;

        foreach (var company in companies)
        {
            try
            {
                var hadChannel = !string.IsNullOrWhiteSpace(company.ChatChannelId);
                await EnsureCompanyChannelInternalAsync(company.Id, ct: ct);
                if (!hadChannel)
                    result.ChannelsEnsured++;

                result.ChannelMembersSynced += await SyncCompanyChannelMembersAsync(company.Id, ct);

                var packages = await _db.CompanyServices
                    .AsNoTracking()
                    .Where(p => p.CompanyId == company.Id)
                    .OrderBy(p => p.Id)
                    .ToListAsync(ct);

                foreach (var package in packages)
                {
                    var hadGroup = !string.IsNullOrWhiteSpace(package.ChatGroupId);
                    var groupStats = await EnsurePackageGroupInternalAsync(package.Id, null, null, ct);
                    if (!hadGroup && groupStats.GroupCreated)
                        result.GroupsEnsured++;
                    result.GroupCoachesSynced += groupStats.CoachesSynced;
                    result.GroupStudentsSynced += groupStats.StudentsSynced;
                }
            }
            catch (Exception ex)
            {
                ChatDiagnostics.Error(_logger, ex, $"Backfill failed for company {company.Id}");
            }
        }

        ChatDiagnostics.Info(_logger,
            $"BackfillCompanyChatData finished — channels={result.ChannelsEnsured}, channelMembers={result.ChannelMembersSynced}, groups={result.GroupsEnsured}, coaches={result.GroupCoachesSynced}, students={result.GroupStudentsSynced}");
        return result;
    }

    public async Task<int> ProcessPendingChatSyncJobsAsync(CancellationToken ct = default)
    {
        if (!IsEnabled)
            return 0;

        if (!await _chatApi.IsReachableAsync(ct))
            return 0;

        var now = DateTime.Now;
        var jobs = await _db.ChatSyncJobs
            .Where(j => (j.Status == ChatSyncJobStatus.Pending || j.Status == ChatSyncJobStatus.Retrying)
                && (j.NextAttemptAt == null || j.NextAttemptAt <= now))
            .OrderBy(j => j.NextAttemptAt ?? j.CreatedAt)
            .Take(20)
            .ToListAsync(ct);

        foreach (var job in jobs)
        {
            await MarkJobRunningAsync(job, ct);

            try
            {
                switch (job.JobType)
                {
                    case ChatSyncJobTypes.CompanyChannel:
                        if (!await CompanyHasChatSubscriptionAsync(job.EntityId, ct))
                        {
                            await MarkChatSyncJobCompletedAsync(ChatSyncJobTypes.CompanyChannel, job.EntityId, ct);
                            break;
                        }

                        await EnsureCompanyChannelInternalAsync(job.EntityId, ct: ct);
                        if (await CompanyHasChannelAsync(job.EntityId, ct))
                            await SyncCompanyChannelMembersAsync(job.EntityId, ct);
                        break;
                    case ChatSyncJobTypes.PackageGroup:
                        var packageCompanyId = await _db.CompanyServices.AsNoTracking()
                            .Where(p => p.Id == job.EntityId)
                            .Select(p => (int?)p.CompanyId)
                            .FirstOrDefaultAsync(ct);
                        if (packageCompanyId is not int pcid || !await CompanyHasChatSubscriptionAsync(pcid, ct))
                        {
                            await MarkChatSyncJobCompletedAsync(ChatSyncJobTypes.PackageGroup, job.EntityId, ct);
                            break;
                        }

                        await EnsurePackageGroupInternalAsync(job.EntityId, null, null, ct);
                        break;
                    default:
                        job.Status = ChatSyncJobStatus.Failed;
                        job.LastError = $"Unknown chat sync job type: {job.JobType}";
                        job.UpdatedAt = now;
                        await _db.SaveChangesAsync(ct);
                        continue;
                }
            }
            catch (Exception ex)
            {
                await EnqueueChatSyncRetryAsync(job.JobType, job.EntityId, job.CompanyId, ex.Message, ct);
            }
        }

        return jobs.Count;
    }

    public async Task EnsureChatSubscribedCompanyChannelsAsync(CancellationToken ct = default)
    {
        if (!IsEnabled || !await _chatApi.IsReachableAsync(ct))
            return;

        var companyIds = await GetChatSubscribedCompanyIdsAsync(ct);
        foreach (var companyId in companyIds)
        {
            try
            {
                await EnsureCompanyChannelInternalAsync(companyId, ct: ct);
            }
            catch (Exception ex)
            {
                ChatDiagnostics.Error(_logger, ex, $"EnsureChatSubscribedCompanyChannels failed for company {companyId}");
            }
        }
    }

    public async Task<int> EnqueueMissingChatSyncJobsAsync(CancellationToken ct = default)
    {
        if (!IsEnabled)
            return 0;

        if (!await _chatApi.IsReachableAsync(ct))
            return 0;

        var chatCompanyIds = await GetChatSubscribedCompanyIdsAsync(ct);
        if (chatCompanyIds.Count == 0)
            return 0;

        var companies = await _db.Companies
            .AsNoTracking()
            .Where(c => c.IsActive != false && chatCompanyIds.Contains(c.Id))
            .ToListAsync(ct);

        var enqueued = 0;
        foreach (var company in companies)
        {
            if (string.IsNullOrWhiteSpace(company.ChatChannelId))
            {
                await EnqueueChatSyncRetryAsync(
                    ChatSyncJobTypes.CompanyChannel,
                    company.Id,
                    company.Id,
                    "ChatChannelId is empty; enqueue missing channel sync.",
                    ct);
                enqueued++;
            }

            var packages = await _db.CompanyServices
                .AsNoTracking()
                .Where(p => p.CompanyId == company.Id)
                .ToListAsync(ct);

            foreach (var package in packages)
            {
                if (string.IsNullOrWhiteSpace(package.ChatGroupId))
                {
                    await EnqueueChatSyncRetryAsync(
                        ChatSyncJobTypes.PackageGroup,
                        package.Id,
                        package.CompanyId,
                        "ChatGroupId is empty; enqueue missing group sync.",
                        ct);
                    enqueued++;
                }
            }
        }

        // Avoid noisy updates when there's nothing to do.
        ChatDiagnostics.Info(_logger, $"EnqueueMissingChatSyncJobsAsync finished — enqueued={enqueued}");
        return enqueued;
    }

    public async Task<int> SyncExistingCompanyChannelsAsync(CancellationToken ct = default)
    {
        ChatDiagnostics.Info(_logger, $"SyncExistingCompanyChannels started — {_chatApi.DescribeConfig()}");

        if (!IsEnabled)
        {
            ChatDiagnostics.Error(_logger, $"Channel sync SKIPPED — Chat is disabled or misconfigured ({_chatApi.DescribeConfig()})");
            return 0;
        }

        if (!await _chatApi.IsReachableAsync(ct))
        {
            ChatDiagnostics.Error(_logger, "Channel sync SKIPPED — Chat server not reachable. Run: cd e:\\Chat-Project\\src\\ChatModule && dotnet run --urls http://localhost:5000");
            return 0;
        }

        var companies = await _db.Companies
            .AsNoTracking()
            .Where(c => c.IsActive != false)
            .ToListAsync(ct);

        var synced = 0;
        foreach (var company in companies)
        {
            try
            {
                var before = company.ChatChannelId;
                await EnsureCompanyChannelInternalAsync(company.Id, ct: ct);

                var after = await _db.Companies
                    .AsNoTracking()
                    .Where(c => c.Id == company.Id)
                    .Select(c => c.ChatChannelId)
                    .FirstOrDefaultAsync(ct);

                if (string.IsNullOrWhiteSpace(before) && !string.IsNullOrWhiteSpace(after))
                    synced++;
            }
            catch (Exception ex)
            {
                ChatDiagnostics.Error(_logger, ex, $"Channel sync failed for company {company.Id}");
            }
        }

        ChatDiagnostics.Info(_logger, $"SyncExistingCompanyChannels finished — created {synced} channel(s)");
        return synced;
    }

    public Task OnStaffJoinedCompanyAsync(int userId, int companyId, CancellationToken ct = default) =>
        SafeRunAsync(async () =>
        {
            await EnsureCompanyChannelInternalAsync(companyId, ct: ct);
            await AddUserToCompanyChannelAsync(userId, companyId, ct);
        }, "staff joined company");

    public Task OnMemberJoinedCompanyAsync(int userId, int companyId, CancellationToken ct = default) =>
        SafeRunAsync(async () =>
        {
            await EnsureCompanyChannelInternalAsync(companyId, ct: ct);
            await AddUserToCompanyChannelAsync(userId, companyId, ct);
        }, "member joined company");

    public Task OnPackageCreatedAsync(
        int companyServiceId,
        int companyId,
        int byUserId,
        IReadOnlyList<int>? teacherUserIds = null,
        CancellationToken ct = default) =>
        SafeRunAsync(async () =>
        {
            ChatDiagnostics.Info(_logger,
                $"OnPackageCreated → packageId={companyServiceId}, companyId={companyId}, byUserId={byUserId}, teachers=[{string.Join(",", teacherUserIds ?? [])}]");

            await EnsureCompanyChannelInternalAsync(companyId, ct: ct);
            await EnsurePackageGroupInternalAsync(companyServiceId, byUserId, teacherUserIds, ct);
        }, "package created");

    public Task OnTeacherAssignedAsync(int companyServiceId, int teacherUserId, CancellationToken ct = default) =>
        SafeRunAsync(() => AddTeacherToPackageGroupAsync(companyServiceId, teacherUserId, ct), "teacher assigned");

    public Task OnStudentEnrolledAsync(int companyServiceId, int studentUserId, CancellationToken ct = default) =>
        SafeRunAsync(() => AddStudentToPackageGroupAsync(companyServiceId, studentUserId, ct), "student enrolled");

    public Task OnCompanyCreatedAsync(int companyId, int createdByUserId, CancellationToken ct = default) =>
        SafeRunAsync(async () =>
        {
            ChatDiagnostics.Info(_logger, $"OnCompanyCreated → companyId={companyId}, createdByUserId={createdByUserId}");
            await EnsureCompanyChannelInternalAsync(companyId, createdByUserId, ct);
        }, "company created");

    private async Task EnsureCompanyChannelInternalAsync(int companyId, int? creatorUserId = null, CancellationToken ct = default)
    {
        ChatDiagnostics.Info(_logger, $"EnsureCompanyChannel → companyId={companyId}");

        if (!await CompanyHasChatSubscriptionAsync(companyId, ct))
        {
            ChatDiagnostics.Info(_logger, $"EnsureCompanyChannel → company {companyId} has no chat subscription, skipping");
            return;
        }

        var company = await _db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct);
        if (company is null)
        {
            ChatDiagnostics.Warn(_logger, $"EnsureCompanyChannel → company {companyId} not found");
            return;
        }

        var adminUser = await GetCompanyAdminUserAsync(companyId, ct);
        if (adminUser is null && creatorUserId is int uid)
            adminUser = await _db.Users.FindAsync([uid], ct);

        if (adminUser is null)
        {
            ChatDiagnostics.Error(_logger, $"EnsureCompanyChannel → no admin user for company {companyId}");
            await EnqueueChatSyncRetryAsync(ChatSyncJobTypes.CompanyChannel, companyId, companyId, "No admin user found for company.", ct);
            return;
        }

        ChatDiagnostics.Info(_logger, $"EnsureCompanyChannel → admin poolUserId={adminUser.Id} username={adminUser.Username}");

        var adminAuth = await EnsureChatUserAsync(adminUser, ct);
        if (adminAuth is null)
        {
            ChatDiagnostics.Error(_logger, $"EnsureCompanyChannel → chat login failed for admin poolUserId={adminUser.Id}");
            await EnqueueChatSyncRetryAsync(ChatSyncJobTypes.CompanyChannel, companyId, companyId, $"Chat login failed for admin user {adminUser.Id}.", ct);
            return;
        }

        var channelName = string.IsNullOrWhiteSpace(company.CompanyName)
            ? $"باشگاه #{companyId}"
            : company.CompanyName.Trim();

        var channelId = await _chatApi.CreateChannelAsync(
            adminAuth.Token,
            channelName,
            "کانال رسمی باشگاه",
            externalRefId: $"club-{companyId}",
            ct: ct);

        if (channelId is null)
        {
            ChatDiagnostics.Error(_logger, $"EnsureCompanyChannel → API returned null for company {companyId} \"{channelName}\"");
            await EnqueueChatSyncRetryAsync(ChatSyncJobTypes.CompanyChannel, companyId, companyId, $"Channel creation returned null for company {companyId}.", ct);
            return;
        }

        company.ChatChannelId = channelId.Value.ToString();
        await _db.SaveChangesAsync(ct);
        await MarkChatSyncJobCompletedAsync(ChatSyncJobTypes.CompanyChannel, companyId, ct);

        ChatDiagnostics.Info(_logger, $"EnsureCompanyChannel → OK channelId={channelId} saved for company {companyId}");
        await SyncCompanyChannelMembersAsync(companyId, ct);
    }

    private async Task<int> SyncCompanyChannelMembersAsync(int companyId, CancellationToken ct)
    {
        var company = await _db.Companies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == companyId, ct);
        if (company is null || !Guid.TryParse(company.ChatChannelId, out var channelId))
        {
            ChatDiagnostics.Warn(_logger, $"SyncCompanyChannelMembers → no channel for company {companyId}");
            return 0;
        }

        var allUserIds = await _db.UserCompanies
            .Where(x => x.CompanyId == companyId && x.IsActive)
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync(ct);

        ChatDiagnostics.Info(_logger, $"SyncCompanyChannelMembers → company {companyId}, users={allUserIds.Count}");

        var synced = 0;
        foreach (var userId in allUserIds)
        {
            var user = await _db.Users.FindAsync([userId], ct);
            if (user is null) continue;

            var auth = await EnsureChatUserAsync(user, ct);
            if (auth is null) continue;

            if (await _chatApi.JoinChannelAsync(auth.Token, channelId, ct))
                synced++;
        }

        ChatDiagnostics.Info(_logger, $"SyncCompanyChannelMembers → company {companyId}, joined={synced}/{allUserIds.Count}");
        return synced;
    }

    private async Task SyncExistingMembersToChannelAsync(int companyId, Guid channelId, string adminToken, CancellationToken ct)
    {
        _ = channelId;
        _ = adminToken;
        await SyncCompanyChannelMembersAsync(companyId, ct);
    }

    private async Task AddUserToCompanyChannelAsync(int userId, int companyId, CancellationToken ct)
    {
        var company = await _db.Companies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == companyId, ct);
        if (company is null || string.IsNullOrWhiteSpace(company.ChatChannelId))
            return;

        if (!Guid.TryParse(company.ChatChannelId, out var channelId))
            return;

        var user = await _db.Users.FindAsync([userId], ct);
        if (user is null) return;

        var auth = await EnsureChatUserAsync(user, ct);
        if (auth is null) return;

        await _chatApi.JoinChannelAsync(auth.Token, channelId, ct);
    }

    private sealed record PackageGroupSyncResult(bool GroupCreated, int CoachesSynced, int StudentsSynced);

    private async Task<PackageGroupSyncResult> EnsurePackageGroupInternalAsync(
        int companyServiceId,
        int? byUserId,
        IReadOnlyList<int>? teacherUserIds = null,
        CancellationToken ct = default)
    {
        ChatDiagnostics.Info(_logger, $"EnsurePackageGroup → packageId={companyServiceId}, byUserId={byUserId}");

        var package = await _db.CompanyServices
            .Include(p => p.ClassSchedule)!.ThenInclude(s => s.ClassTeachers)
            .FirstOrDefaultAsync(p => p.Id == companyServiceId, ct);
        if (package is null)
        {
            ChatDiagnostics.Warn(_logger, $"EnsurePackageGroup → package {companyServiceId} not found");
            await EnqueueChatSyncRetryAsync(ChatSyncJobTypes.PackageGroup, companyServiceId, null, "Package not found.", ct);
            return new PackageGroupSyncResult(false, 0, 0);
        }

        if (!await CompanyHasChatSubscriptionAsync(package.CompanyId, ct))
        {
            ChatDiagnostics.Info(_logger, $"EnsurePackageGroup → company {package.CompanyId} has no chat subscription, skipping");
            return new PackageGroupSyncResult(false, 0, 0);
        }

        var groupCreated = false;
        Guid groupId;

        if (!string.IsNullOrWhiteSpace(package.ChatGroupId) && Guid.TryParse(package.ChatGroupId, out groupId))
        {
            ChatDiagnostics.Info(_logger, $"EnsurePackageGroup → package {companyServiceId} already has group {groupId}");
            await MarkChatSyncJobCompletedAsync(ChatSyncJobTypes.PackageGroup, companyServiceId, ct);
        }
        else
        {
            var creatorAuth = await GetCompanyAdminAuthAsync(package.CompanyId, ct);
            if (creatorAuth is null)
            {
                ChatDiagnostics.Error(_logger, $"EnsurePackageGroup → chat login failed for package {companyServiceId}");
                await EnqueueChatSyncRetryAsync(ChatSyncJobTypes.PackageGroup, companyServiceId, package.CompanyId, $"Chat login failed for company {package.CompanyId}.", ct);
                return new PackageGroupSyncResult(false, 0, 0);
            }

            ChatDiagnostics.Info(_logger, $"EnsurePackageGroup → creating group \"{package.ServiceName}\"");

            var newGroupId = await _chatApi.CreateGroupAsync(
                creatorAuth.Token,
                package.ServiceName,
                $"گروه پکیج {package.ServiceName}",
                [],
                externalRefId: $"package-{companyServiceId}",
                ct);

            if (newGroupId is null)
            {
                ChatDiagnostics.Error(_logger, $"EnsurePackageGroup → API returned null for package {companyServiceId}");
                await EnqueueChatSyncRetryAsync(ChatSyncJobTypes.PackageGroup, companyServiceId, package.CompanyId, $"Group creation returned null for package {companyServiceId}.", ct);
                return new PackageGroupSyncResult(false, 0, 0);
            }

            package.ChatGroupId = newGroupId.Value.ToString();
            await _db.SaveChangesAsync(ct);
            await MarkChatSyncJobCompletedAsync(ChatSyncJobTypes.PackageGroup, companyServiceId, ct);
            groupId = newGroupId.Value;
            groupCreated = true;
            ChatDiagnostics.Info(_logger, $"EnsurePackageGroup → OK groupId={groupId} saved for package {companyServiceId}");
        }

        var syncStats = await SyncPackageGroupMembersAsync(package, groupId, teacherUserIds, ct);
        return new PackageGroupSyncResult(groupCreated, syncStats.CoachesSynced, syncStats.StudentsSynced);
    }

    private async Task<(int CoachesSynced, int StudentsSynced)> SyncPackageGroupMembersAsync(
        CompanyService package,
        Guid groupId,
        IReadOnlyList<int>? teacherUserIds,
        CancellationToken ct)
    {
        var adminAuth = await GetCompanyAdminAuthAsync(package.CompanyId, ct);
        if (adminAuth is null)
            return (0, 0);

        await EnsureCompanyAdminInGroupAsync(package.CompanyId, groupId, adminAuth, ct);

        var teacherIds = teacherUserIds is { Count: > 0 }
            ? teacherUserIds.Distinct().ToList()
            : package.ClassSchedule?.ClassTeachers
                .Where(t => t.EndDate == null)
                .Select(t => t.UserId)
                .Distinct()
                .ToList() ?? [];

        var coachRoleId = await _chatApi.EnsureCoachRoleAsync(adminAuth.Token, groupId, ct);
        var coachesSynced = 0;
        foreach (var teacherId in teacherIds)
        {
            var teacherChatId = await GetChatUserIdAsync(teacherId, ct);
            if (teacherChatId is null) continue;
            if (await _chatApi.AddMemberAsync(adminAuth.Token, groupId, teacherChatId.Value, coachRoleId, ct))
                coachesSynced++;
        }

        var enrolledUserIds = await _db.UserCompanyServices
            .Where(e => e.CompanyServiceId == package.Id && e.UserId != null && !EnrollmentStatus.IsRemoved(e.StatusId))
            .Select(e => e.UserId!.Value)
            .Distinct()
            .ToListAsync(ct);

        var studentsSynced = 0;
        foreach (var studentId in enrolledUserIds)
        {
            if (teacherIds.Contains(studentId)) continue;

            var chatUserId = await GetChatUserIdAsync(studentId, ct);
            if (chatUserId is null) continue;
            if (await _chatApi.AddMemberAsync(adminAuth.Token, groupId, chatUserId.Value, ct: ct))
                studentsSynced++;
            await AddUserToCompanyChannelAsync(studentId, package.CompanyId, ct);
        }

        ChatDiagnostics.Info(_logger,
            $"SyncPackageGroupMembers → package {package.Id} coaches={coachesSynced}/{teacherIds.Count} students={studentsSynced}/{enrolledUserIds.Count}");
        return (coachesSynced, studentsSynced);
    }

    private async Task EnsureCompanyAdminInGroupAsync(
        int companyId,
        Guid groupId,
        ChatAuthResponseDto adminAuth,
        CancellationToken ct)
    {
        var adminUser = await GetCompanyAdminUserAsync(companyId, ct);
        if (adminUser is null) return;

        var adminChatId = await GetChatUserIdAsync(adminUser.Id, ct);
        if (adminChatId is null) return;

        var adminRoleId = await _chatApi.GetGroupAdminRoleIdAsync(adminAuth.Token, groupId, ct);
        if (adminRoleId is null) return;

        await _chatApi.AddMemberAsync(adminAuth.Token, groupId, adminChatId.Value, adminRoleId, ct);
        await _chatApi.SetMemberRoleAsync(adminAuth.Token, groupId, adminChatId.Value, adminRoleId.Value, ct);
    }

    private async Task AddTeacherToPackageGroupAsync(int companyServiceId, int teacherUserId, CancellationToken ct)
    {
        var package = await _db.CompanyServices.FirstOrDefaultAsync(p => p.Id == companyServiceId, ct);
        if (package is null) return;

        if (string.IsNullOrWhiteSpace(package.ChatGroupId))
        {
            await EnsurePackageGroupInternalAsync(companyServiceId, null, null, ct);
            package = await _db.CompanyServices.FirstOrDefaultAsync(p => p.Id == companyServiceId, ct);
            if (package is null || string.IsNullOrWhiteSpace(package.ChatGroupId)) return;
        }

        if (!Guid.TryParse(package.ChatGroupId, out var groupId)) return;

        var adminAuth = await GetCompanyAdminAuthAsync(package.CompanyId, ct);
        if (adminAuth is null) return;

        await EnsureCompanyAdminInGroupAsync(package.CompanyId, groupId, adminAuth, ct);

        var teacherChatId = await GetChatUserIdAsync(teacherUserId, ct);
        if (teacherChatId is null) return;

        var teacherRoleId = await _chatApi.EnsureCoachRoleAsync(adminAuth.Token, groupId, ct);
        await _chatApi.AddMemberAsync(adminAuth.Token, groupId, teacherChatId.Value, teacherRoleId, ct);
    }

    private async Task AddStudentToPackageGroupAsync(int companyServiceId, int studentUserId, CancellationToken ct)
    {
        var package = await _db.CompanyServices.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == companyServiceId, ct);
        if (package is null) return;

        if (string.IsNullOrWhiteSpace(package.ChatGroupId))
        {
            await EnsurePackageGroupInternalAsync(companyServiceId, null, null, ct);
            package = await _db.CompanyServices.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == companyServiceId, ct);
            if (package is null || string.IsNullOrWhiteSpace(package.ChatGroupId)) return;
        }

        if (!Guid.TryParse(package.ChatGroupId, out var groupId)) return;

        var adminAuth = await GetCompanyAdminAuthAsync(package.CompanyId, ct);
        if (adminAuth is null) return;

        await EnsureCompanyAdminInGroupAsync(package.CompanyId, groupId, adminAuth, ct);
        await AddStudentToPackageGroupInternalAsync(package, groupId, adminAuth.Token, studentUserId, ct);
    }

    private async Task AddStudentToPackageGroupInternalAsync(
        CompanyService package,
        Guid groupId,
        string adminToken,
        int studentUserId,
        CancellationToken ct)
    {
        var chatUserId = await GetChatUserIdAsync(studentUserId, ct);
        if (chatUserId is null) return;

        await _chatApi.AddMemberAsync(adminToken, groupId, chatUserId.Value, ct: ct);
        await AddUserToCompanyChannelAsync(studentUserId, package.CompanyId, ct);
    }

    private async Task<ChatAuthResponseDto?> EnsureChatUserAsync(User user, CancellationToken ct)
    {
        var dbUser = await _db.Users.FindAsync([user.Id], ct);
        if (dbUser is null) return null;

        var username = BuildChatUsername(dbUser.Id);
        var displayName = BuildDisplayName(dbUser);
        var externalUserId = dbUser.Id.ToString();

        await _chatApi.ProvisionUserAsync(username, displayName, externalUserId, ct: ct);

        var auth = await _chatApi.CreateSessionAsync(username, displayName, externalUserId, ct: ct);
        if (auth is null) return null;

        if (string.IsNullOrWhiteSpace(dbUser.ChatUserId))
        {
            dbUser.ChatUserId = auth.UserId.ToString();
            await _db.SaveChangesAsync(ct);
        }

        await ApplyChatSiteAccessAsync(dbUser, ct);
        return auth;
    }

    private async Task ApplyChatSiteAccessAsync(User user, CancellationToken ct)
    {
        var access = await ResolveChatSiteAccessAsync(user.Id, ct);
        await _chatApi.SetUserAccessAsync(
            BuildChatUsername(user.Id),
            access.SiteRole,
            access.CanCreateGroup,
            access.CanCreateChannel,
            ct);
    }

    private async Task<(string SiteRole, bool CanCreateGroup, bool CanCreateChannel)> ResolveChatSiteAccessAsync(
        int userId,
        CancellationToken ct)
    {
        var adminRoleIds = await _db.Roles
            .Where(r => r.RoleName == RoleNames.Admin)
            .Select(r => r.Id)
            .ToListAsync(ct);

        if (adminRoleIds.Count == 0)
            adminRoleIds = [RoleIds.LegacyAdminFallback];

        var isCompanyAdmin = await _db.UserCompanies
            .AnyAsync(uc => uc.UserId == userId && uc.IsActive && adminRoleIds.Contains(uc.RoleId), ct);

        if (isCompanyAdmin)
            return (RoleNames.Admin, true, true);

        var isSuperAdmin = await _db.Users
            .AnyAsync(uc => uc.Id == userId && uc.IsSuperAdmin, ct);

        if (isSuperAdmin)
            return (RoleNames.Admin, true, true);

        var isStaff = await _db.UserCompanies
            .AnyAsync(uc => uc.UserId == userId && uc.IsActive, ct);

        if (isStaff)
            return (RoleNames.Member, false, false);

        return (RoleNames.Member, false, false);
    }

    private async Task<Guid?> GetChatUserIdAsync(int userId, CancellationToken ct)
    {
        var user = await _db.Users.FindAsync([userId], ct);
        if (user is null) return null;

        if (!string.IsNullOrWhiteSpace(user.ChatUserId) && Guid.TryParse(user.ChatUserId, out var existing))
            return existing;

        var auth = await EnsureChatUserAsync(user, ct);
        return auth?.UserId;
    }

    private async Task<ChatAuthResponseDto?> GetGroupCreatorAuthAsync(int companyId, int? byUserId, CancellationToken ct)
    {
        if (byUserId is int uid)
        {
            var creator = await _db.Users.FindAsync([uid], ct);
            if (creator is not null)
            {
                var auth = await EnsureChatUserAsync(creator, ct);
                if (auth is not null)
                    return auth;
            }
        }

        return await GetCompanyAdminAuthAsync(companyId, ct);
    }

    private async Task<ChatAuthResponseDto?> GetCompanyAdminAuthAsync(int companyId, CancellationToken ct)
    {
        var admin = await GetCompanyAdminUserAsync(companyId, ct);
        return admin is null ? null : await EnsureChatUserAsync(admin, ct);
    }

    private async Task<List<int>> GetChatSubscribedCompanyIdsAsync(CancellationToken ct) =>
        await _db.CompanySubscriptions
            .Where(s => s.HasChat)
            .Select(s => s.CompanyId)
            .ToListAsync(ct);

    private Task<bool> CompanyHasChatSubscriptionAsync(int companyId, CancellationToken ct) =>
        _db.CompanySubscriptions.AnyAsync(s => s.CompanyId == companyId && s.HasChat, ct);

    private Task<bool> CompanyHasChannelAsync(int companyId, CancellationToken ct) =>
        _db.Companies.AnyAsync(c => c.Id == companyId && c.ChatChannelId != null && c.ChatChannelId != "", ct);

    private async Task<User?> GetCompanyAdminUserAsync(int companyId, CancellationToken ct)
    {
        var adminRoleIds = await _db.Roles
            .Where(r => r.RoleName == RoleNames.Admin)
            .Select(r => r.Id)
            .ToListAsync(ct);

        if (adminRoleIds.Count == 0)
            adminRoleIds = [RoleIds.LegacyAdminFallback];

        var link = await _db.UserCompanies
            .Include(uc => uc.User)
            .Where(uc => uc.CompanyId == companyId && uc.IsActive && adminRoleIds.Contains(uc.RoleId))
            .OrderBy(uc => uc.Id)
            .FirstOrDefaultAsync(ct);

        if (link?.User is not null)
            return link.User;

        return await _db.UserCompanies
            .Include(uc => uc.User)
            .Where(uc => uc.CompanyId == companyId && uc.IsActive)
            .OrderBy(uc => uc.Id)
            .Select(uc => uc.User)
            .FirstOrDefaultAsync(ct);
    }

    private async Task SafeRunAsync(Func<Task> action, string context)
    {
        if (!IsEnabled)
        {
            ChatDiagnostics.Error(_logger,
                $"SKIPPED [{context}] — Chat disabled or misconfigured ({_chatApi.DescribeConfig()}). Check appsettings Chat section.");
            return;
        }

        try
        {
            await action();
        }
        catch (Exception ex)
        {
            ChatDiagnostics.Error(_logger, ex, $"FAILED [{context}]");
        }
    }

    private async Task EnqueueChatSyncRetryAsync(
        string jobType,
        int entityId,
        int? companyId,
        string error,
        CancellationToken ct)
    {
        var job = await _db.ChatSyncJobs
            .Where(j => j.JobType == jobType && j.EntityId == entityId && j.Status != ChatSyncJobStatus.Completed)
            .OrderByDescending(j => j.Id)
            .FirstOrDefaultAsync(ct);

        var now = DateTime.Now;
        if (job is null)
        {
            job = new ChatSyncJob
            {
                JobType = jobType,
                EntityId = entityId,
                CompanyId = companyId,
                Status = ChatSyncJobStatus.Pending,
                AttemptCount = 0,
                CreatedAt = now,
                UpdatedAt = now,
                NextAttemptAt = now.AddMinutes(ChatSyncRetryDefaults.InitialDelayMinutes),
                LastError = TrimError(error)
            };
            _db.ChatSyncJobs.Add(job);
        }
        else
        {
            job.CompanyId ??= companyId;
            job.Status = ChatSyncJobStatus.Retrying;
            job.UpdatedAt = now;
            job.NextAttemptAt = now.AddMinutes(Math.Min(Math.Max(job.AttemptCount, 1), ChatSyncRetryDefaults.MaxBackoffMinutes));
            job.LastError = TrimError(error);
        }

        await _db.SaveChangesAsync(ct);
        ChatDiagnostics.Warn(_logger,
            $"Queued chat sync retry → type={jobType}, entityId={entityId}, nextAttemptAt={job.NextAttemptAt:yyyy-MM-dd HH:mm:ss}, error={job.LastError}");
    }

    private async Task MarkChatSyncJobCompletedAsync(string jobType, int entityId, CancellationToken ct)
    {
        var openJobs = await _db.ChatSyncJobs
            .Where(j => j.JobType == jobType && j.EntityId == entityId && j.Status != ChatSyncJobStatus.Completed)
            .ToListAsync(ct);

        if (openJobs.Count == 0)
            return;

        var now = DateTime.Now;
        foreach (var job in openJobs)
        {
            job.Status = ChatSyncJobStatus.Completed;
            job.CompletedAt = now;
            job.NextAttemptAt = null;
            job.LastError = null;
            job.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(ct);
    }

    private async Task MarkJobRunningAsync(ChatSyncJob job, CancellationToken ct)
    {
        job.Status = ChatSyncJobStatus.Running;
        job.AttemptCount += 1;
        job.LastAttemptAt = DateTime.Now;
        job.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync(ct);
    }

    private static string TrimError(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
            return "Unknown chat sync failure.";

        return error.Length <= ChatSyncRetryDefaults.MaxErrorLength
            ? error
            : error[..ChatSyncRetryDefaults.MaxErrorLength];
    }

    private static string BuildChatUsername(int userId) => $"pool-{userId}";

    private static string BuildDisplayName(User user) =>
        $"{user.FirstName} {user.LastName}".Trim() is { Length: > 0 } name ? name : user.Username;
}
