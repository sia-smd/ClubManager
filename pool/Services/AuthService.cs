using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using System.Security.Claims;

namespace pool.Services;

public class AuthService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly PoolManagerContext _db;

    public AuthService(IHttpContextAccessor httpContextAccessor, PoolManagerContext db)
    {
        _httpContextAccessor = httpContextAccessor;
        _db = db;
    }

    public async Task<LoginResult?> LoginAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return null;

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
            return null;

        var user = await _db.Users
            .Include(u => u.UserCompanies.Where(uc => uc.IsActive))
                .ThenInclude(uc => uc.Role)
            .FirstOrDefaultAsync(u =>
                u.Username == username &&
                u.IsActive != false);

        if (user is null || !PasswordHasher.Verify(password, user.Password))
            return null;

        var staffLink = user.UserCompanies.FirstOrDefault();
        var roleName = staffLink?.Role?.RoleName ?? "Member";
        var displayName = string.Join(" ",
            new[] { user.FirstName, user.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));

        if (string.IsNullOrWhiteSpace(displayName))
            displayName = user.Username;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new("UserId", user.Id.ToString()),
            new("UserRole", roleName),
            new("DisplayName", displayName),
        };

        if (staffLink is not null)
        {
            claims.Add(new Claim("CompanyId", staffLink.CompanyId.ToString()));
            claims.Add(new Claim("RoleId", staffLink.RoleId.ToString()));
        }

        var identity = new ClaimsIdentity(claims, "CustomAuth");
        var principal = new ClaimsPrincipal(identity);

        await httpContext.SignInAsync("CustomAuth", principal, new AuthenticationProperties
        {
            IsPersistent = false
        });

        return new LoginResult
        {
            RoleName = roleName,
            DisplayName = displayName,
            RedirectUrl = "/Home/Index"
        };
    }

    public async Task LogoutAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is not null)
            await httpContext.SignOutAsync("CustomAuth");
    }
}
