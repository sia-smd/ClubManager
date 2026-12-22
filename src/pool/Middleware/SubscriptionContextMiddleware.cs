using Microsoft.Extensions.Options;
using pool.Configuration;
using pool.Helper;
using pool.Services;

namespace pool.Middleware;

public class SubscriptionContextMiddleware
{
    private readonly RequestDelegate _next;

    public SubscriptionContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        CompanySubscriptionAccessor accessor,
        IOptions<ChatOptions> chatOptions)
    {
        var companyId = context.User.GetCompanyId();
        await accessor.LoadAsync(companyId, chatOptions.Value.IsActive);
        await _next(context);
    }
}
