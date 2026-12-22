using Microsoft.EntityFrameworkCore;
using pool.Models;
using pool.Services;

namespace pool.Middleware;

public sealed class CompanyHostMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, PoolManagerContext db,
        CompanyHostContext tenant, IConfiguration config)
    {
        var rawHost = context.Request.Host.Host.Trim('[', ']').TrimEnd('.');
        if (CompanyHostContext.SharedHosts(config).Contains(rawHost, StringComparer.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }
        string host;
        try { host = CompanyHostContext.Normalize(rawHost); }
        catch (InvalidOperationException)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsync("دامنه معتبر نیست");
            return;
        }
        tenant.CompanyId = await db.CompanyDomains.AsNoTracking()
            .Where(d => d.Host == host && d.Company.IsActive != false)
            .Select(d => (int?)d.CompanyId).SingleOrDefaultAsync();
        if (tenant.CompanyId is null)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await context.Response.WriteAsync("باشگاه فعالی برای این دامنه ثبت نشده است");
            return;
        }
        await next(context);
    }
}
