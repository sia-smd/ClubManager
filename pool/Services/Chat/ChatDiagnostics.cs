namespace pool.Services.Chat;

internal static class ChatDiagnostics
{
    public static void Write(ILogger logger, LogLevel level, string message)
    {
        var line = $"[CHAT] {message}";
        Console.WriteLine(line);
        logger.Log(level, "{Message}", line);
    }

    public static void Info(ILogger logger, string message) => Write(logger, LogLevel.Information, message);
    public static void Warn(ILogger logger, string message) => Write(logger, LogLevel.Warning, message);
    public static void Error(ILogger logger, string message) => Write(logger, LogLevel.Error, message);
    public static void Error(ILogger logger, Exception ex, string message) =>
        Write(logger, LogLevel.Error, $"{message} | {ex.GetType().Name}: {ex.Message}");
}
