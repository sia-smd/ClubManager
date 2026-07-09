namespace pool.Services;

public sealed class LoginAttemptResult
{
    public bool Success { get; init; }
    public LoginResult? Result { get; init; }
    public string? ErrorMessage { get; init; }

    public static LoginAttemptResult Succeeded(LoginResult result) =>
        new() { Success = true, Result = result };

    public static LoginAttemptResult Failed(string message) =>
        new() { Success = false, ErrorMessage = message };
}
