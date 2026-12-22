using pool.Models.Dtos.Chat;

namespace pool.Services;

/// <summary>
/// Provisions club chat infrastructure (channel, package groups, members) for a company.
/// </summary>
public class ChatClubProvisioningService
{
    private readonly ChatIntegrationService _chat;
    private readonly ILogger<ChatClubProvisioningService> _logger;

    public ChatClubProvisioningService(
        ChatIntegrationService chat,
        ILogger<ChatClubProvisioningService> logger)
    {
        _chat = chat;
        _logger = logger;
    }

    public async Task<ChatBackfillResultDto> ProvisionCompanyAsync(int companyId, CancellationToken ct = default)
    {
        _logger.LogInformation("Chat provisioning started for company {CompanyId}", companyId);

        var result = await _chat.BackfillCompanyChatDataAsync(companyId, ct);

        _logger.LogInformation(
            "Chat provisioning finished for company {CompanyId} — channels={Channels}, members={Members}, groups={Groups}",
            companyId,
            result.ChannelsEnsured,
            result.ChannelMembersSynced,
            result.GroupsEnsured);

        return result;
    }

    public Task<ChatBackfillResultDto> ProvisionAllCompaniesAsync(CancellationToken ct = default) =>
        _chat.BackfillCompanyChatDataAsync(companyId: null, ct);

    public Task ProvisionCompaniesWithChatSubscriptionAsync(CancellationToken ct = default) =>
        _chat.EnsureChatSubscribedCompanyChannelsAsync(ct);
}
