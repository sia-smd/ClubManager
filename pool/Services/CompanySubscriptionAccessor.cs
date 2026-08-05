using pool.Helper;

namespace pool.Services;

public class CompanySubscriptionAccessor
{
    private readonly CompanySubscriptionService _service;

    public int? CompanyId { get; private set; }
    public bool MembershipActive { get; private set; }
    public bool HasChat { get; private set; }
    public bool HasBot { get; private set; }
    public bool HasSms { get; private set; }
    public bool IsLoaded { get; private set; }

    public CompanySubscriptionAccessor(CompanySubscriptionService service)
    {
        _service = service;
    }

    public async Task LoadAsync(int? companyId, bool chatGloballyEnabled)
    {
        CompanyId = companyId;
        if (companyId is null or <= 0)
        {
            MembershipActive = true;
            HasChat = false;
            HasBot = false;
            HasSms = false;
            IsLoaded = true;
            return;
        }

        MembershipActive = await _service.HasActiveMembershipAsync(companyId.Value);
        HasChat = chatGloballyEnabled && await _service.HasChatAsync(companyId.Value);
        HasBot = await _service.HasBotAsync(companyId.Value);
        HasSms = await _service.HasSmsAsync(companyId.Value);
        IsLoaded = true;
    }
}
