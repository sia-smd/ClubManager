using pool.Helper;
using pool.Models.Dtos;

namespace pool.Services;

public sealed class LoginResult
{
    public string? RoleName { get; init; }
    public string? DisplayName { get; init; }

    public string RedirectUrl { get; init; } = "/Home/Index";

    public bool RequiresCompanySelection { get; init; }

    public List<LoginCompanyOptionDto>? Companies { get; init; }

    public bool IsAdmin => AdminClaims.IsAdminRole(RoleName ?? "");
}
