namespace pool.Helper;

/// <summary>
/// وضعیت‌های ChatSyncJob.Status
/// </summary>
public static class ChatSyncJobStatus
{
    public const string Pending = "Pending";
    public const string Running = "Running";
    public const string Retrying = "Retrying";
    public const string Failed = "Failed";
    public const string Completed = "Completed";
}

/// <summary>
/// انواع ChatSyncJob.JobType
/// </summary>
public static class ChatSyncJobTypes
{
    public const string CompanyChannel = "CompanyChannel";
    public const string PackageGroup = "PackageGroup";
}

public static class ChatSyncRetryDefaults
{
    public const int InitialDelayMinutes = 1;
    public const int MaxBackoffMinutes = 10;
    public const int MaxErrorLength = 1000;
}
