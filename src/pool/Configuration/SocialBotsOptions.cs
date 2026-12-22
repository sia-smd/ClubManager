namespace pool.Configuration;

public class SocialBotsOptions
{
    public const string SectionName = "SocialBots";

    public bool Enabled { get; set; } = true;

    public string? ClubApiBaseUrl { get; set; }

    public SocialBotsSystemBotOptions SystemBot { get; set; } = new();
}

public class SocialBotsSystemBotOptions
{
    public bool Enabled { get; set; }

    /// <summary>1=Telegram, 2=Bale</summary>
    public int Platform { get; set; } = 2;

    public string Name { get; set; } = "ربات سامانه";

    public string? Username { get; set; }

    public string? Token { get; set; }
}
