using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;

namespace pool.Middleware;

/// <summary>
/// Ensures authenticated club users still belong to the company in their auth cookie.
/// </summary>
public sealed class CompanyTenantMiddleware
{
    private readonly RequestDelegate _next;

    public CompanyTenantMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, PoolManagerContext db, pool.Services.CompanyHostContext tenant)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        if (AdminClaims.IsSuperAdmin(context.User))
        {
            await _next(context);
            return;
        }

        if (tenant.CompanyId is int hostCompanyId && context.User.GetCompanyId() != hostCompanyId)
        {
            await RejectAsync(context, "نشست ورود متعلق به این باشگاه نیست. دوباره وارد شوید.");
            return;
        }

        var path = context.Request.Path.Value ?? "";
        if (path.StartsWith("/Auth", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var userId = context.User.GetUserId();
        var companyId = context.User.GetCompanyId();
        if (userId is null or <= 0 || companyId is null or <= 0)
        {
            await RejectAsync(context, "نشست ورود نامعتبر است. دوباره وارد شوید.");
            return;
        }

        var hasAccess = await db.UserCompanies.AsNoTracking().AnyAsync(uc =>
            uc.UserId == userId.Value &&
            uc.CompanyId == companyId.Value &&
            uc.IsActive);

        if (!hasAccess)
        {
            await RejectAsync(context, "دسترسی شما به این باشگاه لغو شده است. دوباره وارد شوید.");
            return;
        }

        await _next(context);
    }

    private static async Task RejectAsync(HttpContext context, string message)
    {
        await context.SignOutAsync("CustomAuth");
        context.Session.Clear();

        if (WantsJson(context))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsJsonAsync(new
            {
                type = "error",
                title = "دسترسی",
                message
            });
            return;
        }

        context.Response.Redirect("/Auth/Login");
    }

    private static bool WantsJson(HttpContext context) =>
        context.Request.Method != HttpMethods.Get ||
        context.Request.Headers.Accept.Any(a => a?.Contains("json", StringComparison.OrdinalIgnoreCase) == true) ||
        context.Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;
}
