using pool.Helper;
using SocialBots.Infrastructure.Abstractions;

namespace pool.Services;

public class CompanySubscriptionAccessor
{
    private readonly CompanySubscriptionService _service;
    private readonly CompanyBotSetupService _botSetup;

    public int? CompanyId { get; private set; }
    public bool MembershipActive { get; private set; }
    public bool HasChat { get; private set; }
    public bool HasBot { get; private set; }
    public bool HasBotRegistered { get; private set; }
    public bool HasSms { get; private set; }
    public bool IsLoaded { get; private set; }

    public CompanySubscriptionAccessor(CompanySubscriptionService service, CompanyBotSetupService botSetup)
    {
        _service = service;
        _botSetup = botSetup;
    }

    public async Task LoadAsync(int? companyId, bool chatGloballyEnabled)
    {
        CompanyId = companyId;
        if (companyId is null or <= 0)
        {
            MembershipActive = true;
            HasChat = false;
            HasBot = false;
            HasBotRegistered = false;
            HasSms = false;
            IsLoaded = true;
            return;
        }

        MembershipActive = await _service.HasActiveMembershipAsync(companyId.Value);
        HasChat = chatGloballyEnabled && await _service.HasChatAsync(companyId.Value);
        HasBot = await _service.HasBotAsync(companyId.Value);
        HasSms = await _service.HasSmsAsync(companyId.Value);
        HasBotRegistered = false;
        if (HasBot)
        {
            try
            {
                HasBotRegistered = await _botSetup.IsRegisteredAsync(companyId.Value);
            }
            catch
            {
                HasBotRegistered = false;
            }
        }

        IsLoaded = true;
    }

    public void SetBotRegistered(bool value) => HasBotRegistered = value;
}
