namespace pool.Models.Dtos.Admin;

public class CompanyBotSetupDto
{
    public int CompanyId { get; set; }
    public int Mode { get; set; }
    public string ModeName { get; set; } = "";
    public int Status { get; set; }
    public string StatusName { get; set; } = "";
    public int Platform { get; set; }
    public string? DisplayName { get; set; }
    public string? Username { get; set; }
    public Guid? SocialBotId { get; set; }
    public string? RequestNote { get; set; }
    public DateTime? RequestedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? AdminNote { get; set; }
    public bool IsRegistered { get; set; }
    public bool SystemBotAvailable { get; set; }
    /// <summary>ربات‌های سامانه فعال که باشگاه می‌تواند انتخاب کند.</summary>
    public List<SystemBotOptionDto> ActiveSystemBots { get; set; } = [];
    public string? CompanyName { get; set; }
}

public class SystemBotOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Username { get; set; }
    public int Platform { get; set; } = 2;
}

public class CompanyBotOwnTokenRequestDto
{
    public string Name { get; set; } = "";
    public int Platform { get; set; } = 2;
    public string Token { get; set; } = "";
    public string? Username { get; set; }
}

public class CompanyBotCustomRequestDto
{
    public string? Note { get; set; }
    public int Platform { get; set; } = 2;
}

public class BotCustomRequestListItemDto
{
    public int CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public int Mode { get; set; }
    public int Status { get; set; }
    public string StatusName { get; set; } = "";
    public int Platform { get; set; }
    public string? RequestNote { get; set; }
    public DateTime? RequestedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? AdminNote { get; set; }
    public string? DisplayName { get; set; }
    public string? Username { get; set; }
}

public class BotCustomFulfillRequestDto
{
    public int CompanyId { get; set; }
    public string Name { get; set; } = "";
    public int Platform { get; set; } = 2;
    public string Token { get; set; } = "";
    public string? Username { get; set; }
    public string? AdminNote { get; set; }
}

public class BotCustomRejectRequestDto
{
    public int CompanyId { get; set; }
    public string? AdminNote { get; set; }
}

public class SystemBotSettingDto
{
    public int Id { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsConfigured { get; set; }
    public int Platform { get; set; } = 2;
    public string Name { get; set; } = "ربات سامانه";
    public string? Username { get; set; }
    public string? TokenMasked { get; set; }
    public bool HasToken { get; set; }
    public Guid? SocialBotId { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class SystemBotSaveRequestDto
{
    /// <summary>خالی = ایجاد توکن جدید.</summary>
    public int? Id { get; set; }
    public bool IsEnabled { get; set; } = true;
    public int Platform { get; set; } = 2;
    public string Name { get; set; } = "ربات سامانه";
    public string? Username { get; set; }
    /// <summary>اگر خالی بماند و قبلاً توکن باشد، همان توکن قبلی می‌ماند.</summary>
    public string? Token { get; set; }
}

public class SystemBotSetEnabledRequestDto
{
    public int Id { get; set; }
    public bool IsEnabled { get; set; }
}

public class SystemBotActivateRequestDto
{
    public int? SystemBotSettingId { get; set; }
}
