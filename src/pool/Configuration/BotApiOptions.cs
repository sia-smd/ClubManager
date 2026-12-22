namespace pool.Configuration;

public class BotApiOptions
{
    public const string SectionName = "BotApi";

    public bool Enabled { get; set; } = true;

    /// <summary>کلید مشترک برای فراخوانی از SocialBots (هدر X-Api-Key).</summary>
    public string ApiKey { get; set; } = "";

    /// <summary>شناسه باشگاه پیش‌فرض وقتی در درخواست companyId نباشد.</summary>
    public int DefaultCompanyId { get; set; } = 1;
}
