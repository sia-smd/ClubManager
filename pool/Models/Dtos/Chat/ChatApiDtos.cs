using pool.Helper;

namespace pool.Models.Dtos.Chat;

public class ChatSessionRequestDto
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? ExternalUserId { get; set; }
    public string? AvatarUrl { get; set; }
}

public class ChatProvisionRequestDto
{
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? ExternalUserId { get; set; }
    public string? AvatarUrl { get; set; }
}

public class ChatProvisionResponseDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? ExternalUserId { get; set; }
}

public class ChatAuthResponseDto
{
    public string Token { get; set; } = "";
    public Guid UserId { get; set; }
    public Guid SiteId { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public string SiteRole { get; set; } = RoleNames.Member;
    public bool CanCreateGroup { get; set; }
    public bool CanCreateChannel { get; set; }
}

public class SetUserAccessRequestDto
{
    public string? SiteRole { get; set; }
    public bool? CanCreateGroup { get; set; }
    public bool? CanCreateChannel { get; set; }
}

public class ChatUserAccessDto
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = "";
    public string SiteRole { get; set; } = RoleNames.Member;
    public bool CanCreateGroup { get; set; }
    public bool CanCreateChannel { get; set; }
}

public class ChatCreateRequestDto
{
    public string Type { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public List<Guid>? MemberUserIds { get; set; }
    public string? ExternalRefId { get; set; }
}

public class ChatConflictResponseDto
{
    public string? Error { get; set; }
    public Guid ExistingChatId { get; set; }
}

public class ChatIdResponseDto
{
    public Guid Id { get; set; }
}

public class ChatAddMemberRequestDto
{
    public Guid UserId { get; set; }
    public Guid? RoleId { get; set; }
}

public class ChatRoleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public int Priority { get; set; }
    public bool IsDefault { get; set; }
}

public class ChatCreateRoleRequestDto
{
    public string Name { get; set; } = "";
    public string Color { get; set; } = "#f59e0b";
    public int Priority { get; set; } = 25;
    public Dictionary<string, bool> Permissions { get; set; } = new();
}

public class ChatBackfillResultDto
{
    public int CompaniesProcessed { get; set; }
    public int ChannelsEnsured { get; set; }
    public int ChannelMembersSynced { get; set; }
    public int GroupsEnsured { get; set; }
    public int GroupCoachesSynced { get; set; }
    public int GroupStudentsSynced { get; set; }
}
