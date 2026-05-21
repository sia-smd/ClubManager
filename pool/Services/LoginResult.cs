using pool.Helper;

namespace pool.Services;

public sealed class LoginResult
{
    public required string RoleName { get; init; }
    public required string DisplayName { get; init; }

    public string RedirectUrl { get; init; } = "/Home/Index";

    public bool IsAdmin => AdminClaims.IsAdminRole(RoleName);
}
