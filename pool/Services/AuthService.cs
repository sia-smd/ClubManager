using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos;
using System.Security.Claims;

namespace pool.Services;

public class AuthService
{
    public const string PendingLoginUserIdKey = "PendingLoginUserId";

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
            .FirstOrDefaultAsync(u =>
                u.Username == username &&
                u.IsActive != false);

        if (user is null || !PasswordHasher.Verify(password, user.Password))
            return null;

        var companyLinks = await GetActiveCompanyLinksAsync(user.Id);

        if (companyLinks.Count > 1)
        {
            httpContext.Session.SetInt32(PendingLoginUserIdKey, user.Id);

            return new LoginResult
            {
                RequiresCompanySelection = true,
                Companies = companyLinks,
                RedirectUrl = "/Auth/Login"
            };
        }

        UserCompany? selectedLink = null;
        LoginCompanyOptionDto? selected = companyLinks.FirstOrDefault();
        if (selected is not null)
        {
            selectedLink = await _db.UserCompanies
                .Include(uc => uc.Role)
                .FirstOrDefaultAsync(uc =>
                    uc.UserId == user.Id &&
                    uc.CompanyId == selected.CompanyId &&
                    uc.IsActive);
        }

        await SignInAsync(user, selected, selectedLink);

        var roleName = selectedLink?.Role?.RoleName ?? selected?.RoleName ?? "Member";
        var displayName = BuildDisplayName(user);

        return new LoginResult
        {
            RoleName = roleName,
            DisplayName = displayName,
            RedirectUrl = "/Home/Index",
            RequiresCompanySelection = false
        };
    }

    public async Task<LoginResult?> CompleteLoginWithCompanyAsync(int companyId)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
            return null;

        var userId = httpContext.Session.GetInt32(PendingLoginUserIdKey);
        if (userId is null)
            return null;

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Id == userId.Value && u.IsActive != false);

        if (user is null)
        {
            httpContext.Session.Remove(PendingLoginUserIdKey);
            return null;
        }

        var link = await _db.UserCompanies
            .Include(uc => uc.Role)
            .Where(uc => uc.UserId == user.Id && uc.CompanyId == companyId && uc.IsActive)
            .FirstOrDefaultAsync();

        if (link is null)
            return null;

        var company = await _db.Companies.FindAsync(companyId);
        if (company is null || company.IsActive == false)
            return null;

        await SignInAsync(user, new LoginCompanyOptionDto
        {
            CompanyId = companyId,
            CompanyName = company.CompanyName ?? $"شرکت {companyId}",
            RoleName = link.Role?.RoleName,
            RoleFarsiName = link.Role?.FarsiName
        }, link);

        httpContext.Session.Remove(PendingLoginUserIdKey);

        return new LoginResult
        {
            RoleName = link.Role?.RoleName ?? "Member",
            DisplayName = BuildDisplayName(user),
            RedirectUrl = "/Home/Index",
            RequiresCompanySelection = false
        };
    }

    private async Task<List<LoginCompanyOptionDto>> GetActiveCompanyLinksAsync(int userId) =>
        await (
            from uc in _db.UserCompanies
            join c in _db.Companies on uc.CompanyId equals c.Id
            join r in _db.Roles on uc.RoleId equals r.Id
            where uc.UserId == userId && uc.IsActive && (c.IsActive == null || c.IsActive == true)
            orderby c.CompanyName
            select new LoginCompanyOptionDto
            {
                CompanyId = uc.CompanyId,
                CompanyName = c.CompanyName ?? $"شرکت {uc.CompanyId}",
                RoleName = r.RoleName,
                RoleFarsiName = r.FarsiName
            })
            .ToListAsync();

    private async Task SignInAsync(User user, LoginCompanyOptionDto? companyOption, UserCompany? link = null)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
            return;

        if (link is null && companyOption is not null)
        {
            link = await _db.UserCompanies
                .Include(uc => uc.Role)
                .FirstOrDefaultAsync(uc =>
                    uc.UserId == user.Id &&
                    uc.CompanyId == companyOption.CompanyId &&
                    uc.IsActive);
        }

        var roleName = link?.Role?.RoleName ?? companyOption?.RoleName ?? "Member";
        var displayName = BuildDisplayName(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new("UserId", user.Id.ToString()),
            new("UserRole", roleName),
            new("DisplayName", displayName),
        };

        if (link is not null)
        {
            claims.Add(new Claim("CompanyId", link.CompanyId.ToString()));
            claims.Add(new Claim("RoleId", link.RoleId.ToString()));
        }
        else if (companyOption is not null)
        {
            claims.Add(new Claim("CompanyId", companyOption.CompanyId.ToString()));
        }

        var identity = new ClaimsIdentity(claims, "CustomAuth");
        var principal = new ClaimsPrincipal(identity);

        await httpContext.SignInAsync("CustomAuth", principal, new AuthenticationProperties
        {
            IsPersistent = false
        });
    }

    private static string BuildDisplayName(User user)
    {
        var displayName = string.Join(" ",
            new[] { user.FirstName, user.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));

        return string.IsNullOrWhiteSpace(displayName) ? user.Username : displayName;
    }

    public async Task LogoutAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is not null)
        {
            httpContext.Session.Remove(PendingLoginUserIdKey);
            await httpContext.SignOutAsync("CustomAuth");
        }
    }
}
