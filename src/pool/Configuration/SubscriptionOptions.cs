namespace pool.Configuration;

public class SubscriptionOptions
{
    public const string SectionName = "Subscription";

    public decimal DefaultDailyDeductionRate { get; set; } = 1_000_000;
}
