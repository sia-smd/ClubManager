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
    private readonly CompanySubscriptionService _subscriptionService;
    private readonly PermissionService _permissionService;
    private readonly CompanyHostContext _tenant;

    public AuthService(
        IHttpContextAccessor httpContextAccessor,
        PoolManagerContext db,
        CompanySubscriptionService subscriptionService,
        PermissionService permissionService,
        CompanyHostContext tenant)
    {
        _httpContextAccessor = httpContextAccessor;
        _db = db;
        _subscriptionService = subscriptionService;
        _permissionService = permissionService;
        _tenant = tenant;
    }

    public async Task<LoginAttemptResult> LoginAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return LoginAttemptResult.Failed("نام کاربری و رمز عبور الزامی است");

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
            return LoginAttemptResult.Failed("خطا در برقراری نشست ورود");

        var loginInput = username.Trim();
        var user = await FindUserForLoginAsync(loginInput);

        if (user is null)
            return LoginAttemptResult.Failed("نام کاربری یا رمز عبور اشتباه است");

        if (user.IsActive == false)
            return LoginAttemptResult.Failed("حساب کاربری شما غیرفعال است. با مدیر تماس بگیرید");

        if (!PasswordHasher.Verify(password, user.Password, user.RealPass))
            return LoginAttemptResult.Failed("نام کاربری یا رمز عبور اشتباه است");

        if (PasswordHasher.NeedsRehash(user.Password, password, user.RealPass))
        {
            user.Password = PasswordHasher.ToMd5HexUnicode(password);
            await _db.SaveChangesAsync();
        }

        if (user.IsSuperAdmin)
        {
            await SignInAsSuperAdminAsync(user);
            return LoginAttemptResult.Succeeded(new LoginResult
            {
                RoleName = AdminClaims.SuperAdminRoleName,
                DisplayName = BuildDisplayName(user),
                RedirectUrl = "/Home/Index",
                RequiresCompanySelection = false
            });
        }

        var companyLinks = await GetActiveCompanyLinksAsync(user.Id);
        if (companyLinks.Count == 0)
        {
            return LoginAttemptResult.Failed(
                "حساب شما به هیچ شرکت فعالی متصل نیست. با مدیر سیستم تماس بگیرید.");
        }

        if (companyLinks.Count > 1)
        {
            httpContext.Session.SetInt32(PendingLoginUserIdKey, user.Id);

            return LoginAttemptResult.Succeeded(new LoginResult
            {
                RequiresCompanySelection = true,
                Companies = companyLinks,
                RedirectUrl = "/Auth/Login"
            });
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

        var roleName = selectedLink?.Role?.RoleName ?? selected?.RoleName ?? RoleNames.Member;
        var displayName = BuildDisplayName(user);
        var redirectUrl = await ResolveRedirectUrlAsync(user.Id, roleName, selected?.CompanyId);

        return LoginAttemptResult.Succeeded(new LoginResult
        {
            RoleName = roleName,
            DisplayName = displayName,
            RedirectUrl = redirectUrl,
            RequiresCompanySelection = false
        });
    }

    private async Task<User?> FindUserForLoginAsync(string loginInput)
    {
        if (string.IsNullOrWhiteSpace(loginInput))
            return null;

        var candidates = await _db.Users
            .Where(u => u.IsActive != false)
            .ToListAsync();

        return candidates.FirstOrDefault(u => UserLoginMatcher.Matches(u, loginInput));
    }

    public async Task<LoginResult?> CompleteLoginWithCompanyAsync(int companyId)
    {
        if (_tenant.CompanyId is int hostCompanyId && hostCompanyId != companyId)
            return null;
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

        var links = await _db.UserCompanies
            .Include(uc => uc.Role)
            .Where(uc => uc.UserId == user.Id && uc.CompanyId == companyId && uc.IsActive)
            .ToListAsync();

        var link = links
            .OrderByDescending(uc => uc.Role != null && AdminClaims.IsAdminRole(uc.Role.RoleName))
            .FirstOrDefault();

        if (link is null)
            return null;

        var company = await _db.Companies.FindAsync(companyId);
        if (company is not null && company.IsActive == false)
            return null;

        await SignInAsync(user, new LoginCompanyOptionDto
        {
            CompanyId = companyId,
            CompanyName = company?.CompanyName ?? $"شرکت {companyId}",
            RoleName = link.Role?.RoleName,
            RoleFarsiName = link.Role?.FarsiName
        }, link);

        httpContext.Session.Remove(PendingLoginUserIdKey);

        var roleName = link.Role?.RoleName ?? RoleNames.Member;
        return new LoginResult
        {
            RoleName = roleName,
            DisplayName = BuildDisplayName(user),
            RedirectUrl = await ResolveRedirectUrlAsync(user.Id, roleName, companyId),
            RequiresCompanySelection = false
        };
    }

    private async Task<string> ResolveRedirectUrlAsync(int userId, string roleName, int? companyId)
    {
        if (companyId is null or <= 0)
            return "/Home/Index";

        if (AdminClaims.IsAdminRole(roleName))
        {
            if (!await _subscriptionService.HasActiveMembershipAsync(companyId.Value))
                return "/Subscription/Index";
            return "/Home/Index";
        }

        if (!await _subscriptionService.HasActiveMembershipAsync(companyId.Value))
            return "/Subscription/StaffExpired";

        return "/Home/Index";
    }

    private async Task<List<LoginCompanyOptionDto>> GetActiveCompanyLinksAsync(int userId)
    {
        var rows = await (
            from uc in _db.UserCompanies
            join c in _db.Companies on uc.CompanyId equals c.Id into companyGroup
            from c in companyGroup.DefaultIfEmpty()
            join r in _db.Roles on uc.RoleId equals r.Id into roleGroup
            from r in roleGroup.DefaultIfEmpty()
            where uc.UserId == userId
                  && uc.IsActive
                  && (_tenant.CompanyId == null || uc.CompanyId == _tenant.CompanyId)
                  && (c == null || c.IsActive != false)
            orderby c != null ? c.CompanyName : null
            select new LoginCompanyOptionDto
            {
                CompanyId = uc.CompanyId,
                CompanyName = c != null ? (c.CompanyName ?? $"شرکت {uc.CompanyId}") : $"شرکت {uc.CompanyId}",
                RoleName = r != null ? r.RoleName : null,
                RoleFarsiName = r != null ? r.FarsiName : null
            })
            .ToListAsync();

        return rows
            .GroupBy(x => x.CompanyId)
            .Select(g => g.OrderByDescending(x => AdminClaims.IsAdminRole(x.RoleName)).First())
            .OrderBy(x => x.CompanyName)
            .ToList();
    }

    public async Task<List<LoginCompanyOptionDto>> GetSwitchableCompaniesAsync(int userId) =>
        await GetActiveCompanyLinksAsync(userId);

    public async Task<LoginResult?> SwitchCompanyAsync(int userId, int companyId)
    {
        if (_tenant.CompanyId is int hostCompanyId && hostCompanyId != companyId)
            return null;
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.IsActive != false);
        if (user is null)
            return null;

        var links = await _db.UserCompanies
            .Include(uc => uc.Role)
            .Where(uc => uc.UserId == userId && uc.CompanyId == companyId && uc.IsActive)
            .ToListAsync();

        var link = links
            .OrderByDescending(uc => uc.Role != null && AdminClaims.IsAdminRole(uc.Role.RoleName))
            .FirstOrDefault();

        if (link is null)
            return null;

        var company = await _db.Companies.FindAsync(companyId);
        if (company is not null && company.IsActive == false)
            return null;

        await SignInAsync(user, new LoginCompanyOptionDto
        {
            CompanyId = companyId,
            CompanyName = company?.CompanyName ?? $"شرکت {companyId}",
            RoleName = link.Role?.RoleName,
            RoleFarsiName = link.Role?.FarsiName
        }, link);

        var roleName = link.Role?.RoleName ?? RoleNames.Member;
        return new LoginResult
        {
            RoleName = roleName,
            DisplayName = BuildDisplayName(user),
            RedirectUrl = await ResolveRedirectUrlAsync(user.Id, roleName, companyId),
            RequiresCompanySelection = false
        };
    }

    private async Task SignInAsSuperAdminAsync(User user)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext is null)
            return;

        var displayName = BuildDisplayName(user);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new("UserId", user.Id.ToString()),
            new("UserRole", AdminClaims.SuperAdminRoleName),
            new(ClaimsPrincipalExtensions.UserRoleFarsiClaimType, "سوپر ادمین"),
            new("DisplayName", displayName),
        };

        foreach (var code in await _permissionService.GetPermissionCodesForRoleAsync(null, AdminClaims.SuperAdminRoleName))
            claims.Add(new Claim(AppPermissions.ClaimType, code));

        var identity = new ClaimsIdentity(claims, "CustomAuth");
        await httpContext.SignInAsync("CustomAuth", new ClaimsPrincipal(identity), new AuthenticationProperties
        {
            IsPersistent = false
        });
    }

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

        var roleName = link?.Role?.RoleName ?? companyOption?.RoleName ?? RoleNames.Member;
        var roleFarsiName = link?.Role?.FarsiName ?? companyOption?.RoleFarsiName;
        var displayName = BuildDisplayName(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new("UserId", user.Id.ToString()),
            new("UserRole", roleName),
            new(ClaimsPrincipalExtensions.UserRoleFarsiClaimType, RoleDisplayHelper.ToFarsiDisplay(roleName, roleFarsiName)),
            new("DisplayName", displayName),
        };

        if (link is not null)
        {
            claims.Add(new Claim("CompanyId", link.CompanyId.ToString()));
            claims.Add(new Claim("RoleId", link.RoleId.ToString()));
            var companyName = companyOption?.CompanyName;
            if (string.IsNullOrWhiteSpace(companyName))
            {
                var company = await _db.Companies.AsNoTracking()
                    .Where(c => c.Id == link.CompanyId)
                    .Select(c => c.CompanyName)
                    .FirstOrDefaultAsync();
                companyName = company ?? $"شرکت {link.CompanyId}";
            }
            claims.Add(new Claim(ClaimsPrincipalExtensions.CompanyNameClaimType, companyName));
        }
        else if (companyOption is not null)
        {
            claims.Add(new Claim("CompanyId", companyOption.CompanyId.ToString()));
            claims.Add(new Claim(ClaimsPrincipalExtensions.CompanyNameClaimType,
                companyOption.CompanyName ?? $"شرکت {companyOption.CompanyId}"));
        }

        foreach (var code in await _permissionService.GetPermissionCodesForRoleAsync(link?.RoleId, roleName))
            claims.Add(new Claim(AppPermissions.ClaimType, code));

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
