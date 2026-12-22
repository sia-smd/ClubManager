namespace pool.Configuration;

public class ChatOptions
{
    public const string SectionName = "Chat";

    /// <summary>
  /// Master switch for chat integration. When false, the app does not call chat APIs or sync data.
    /// </summary>
    public bool HasChat { get; set; }

    /// <summary>Legacy alias — kept for older configs. Prefer HasChat.</summary>
    public bool Enabled { get; set; }

    public bool IsActive => HasChat || Enabled;

    public string BaseUrl { get; set; } = "http://localhost:5000";
    public string SiteKey { get; set; } = "";
}
