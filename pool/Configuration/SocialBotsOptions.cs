namespace pool.Configuration;

public class SocialBotsOptions
{
    public const string SectionName = "SocialBots";

    public bool Enabled { get; set; } = true;
    public string BaseUrl { get; set; } = "http://localhost:5014";

    /// <summary>اگر ApiKey داشته باشید، اولویت با آن است.</summary>
    public string? ApiKey { get; set; }

    /// <summary>در غیر این صورت با این حساب JWT می‌گیرد.</summary>
    public string Username { get; set; } = "club";
    public string Password { get; set; } = "Club@123";
}
